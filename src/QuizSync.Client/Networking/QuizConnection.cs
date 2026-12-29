using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using QuizSync.Shared.Protocol;

namespace QuizSync.Client.Networking;

/// <summary>Kết quả một lần gửi đáp án qua UDP (gồm cả các lần gửi lại).</summary>
public sealed record AnswerSendResult(int Seq, int Attempts, string? AckStatus, string? AckReason, string? TransportError)
{
    public bool HasAck => AckStatus is not null;
}

/// <summary>Một mẫu PING/PONG: RTT đo tại client, độ lệch ước lượng và giờ server lúc nhận PONG.</summary>
public sealed record ClockSample(long RttMs, long OffsetMs, long ServerAtReceiveMs, long LocalReceivedAtMs, long StopwatchTimestamp = 0);

/// <summary>
/// Kết nối của một người chơi tới server: TCP cho phòng chơi và ACK/RESULT,
/// UDP cho bản tin ANSWER. Mọi lời gọi mạng đều bất đồng bộ.
/// </summary>
public sealed class QuizConnection : IDisposable
{
    private const int ConnectTimeoutMs = 5000;
    private const int WelcomeTimeoutMs = 5000;
    private const int PingTimeoutMs = 1000;
    private const int DefaultClockSamples = 5;
    private const int ClockSyncIntervalMs = 5000;
    private const int ClockSyncRetryMs = 1000;

    private readonly ConnectionSettings _settings;
    private readonly TcpClient _tcp = new();
    private readonly CancellationTokenSource _cts = new();
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly object _waiterLock = new();
    private readonly object _clockLock = new();
    private readonly List<AckWaiter> _ackWaiters = new();
    private IReadOnlyList<ClockSample> _clockSamples = Array.Empty<ClockSample>();
    private readonly TaskCompletionSource<ServerMessage> _welcome =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ConcurrentQueue<ServerMessage> _inbox = new();

    private StreamReader? _reader;
    private StreamWriter? _writer;
    private UdpClient? _udp;
    private TaskCompletionSource<ServerMessage>? _pendingPong;
    private volatile bool _closed;
    private volatile bool _closingByUser;
    private volatile bool _hasClockOffset;
    private volatile bool _clockSyncFinished;
    private int _disposed;
    private int _seq;
    private int _clockRound;
    private long _clockOffsetMs;
    private long _rttMs;
    private long _anchorTimestamp;
    private long _anchorServerMs;
    private volatile string? _disconnectReason;

    private sealed record AckWaiter(int QuestionId, int Seq, TaskCompletionSource<ServerMessage> Completion);

    private QuizConnection(ConnectionSettings settings, bool isHost)
    {
        _settings = settings;
        IsHost = isHost;
    }

    public bool IsHost { get; }
    public ConnectionSettings Settings => _settings;
    public string RoomId { get; private set; } = "";
    public string PlayerId { get; private set; } = "";
    /// <summary>Mã phiên UDP. Không hiển thị và không ghi vào log.</summary>
    public string SessionId { get; private set; } = "";
    public bool HasClockOffset => _hasClockOffset;
    public bool ClockSyncFinished => _clockSyncFinished;
    public long ClockOffsetMs => Interlocked.Read(ref _clockOffsetMs);
    public long RttMs => Interlocked.Read(ref _rttMs);
    /// <summary>Số vòng đồng bộ giờ đã hoàn tất (tăng sau mỗi lần cập nhật offset).</summary>
    public int ClockRound => Volatile.Read(ref _clockRound);
    /// <summary>Các mẫu PING/PONG của vòng đồng bộ giờ gần nhất.</summary>
    public IReadOnlyList<ClockSample> ClockSamples { get { lock (_clockLock) return _clockSamples; } }
    /// <summary>
    /// Giờ server hiện tại: neo theo đồng hồ đơn điệu (Stopwatch) từ mốc PONG tốt nhất,
    /// nên không bị ảnh hưởng nếu giờ hệ thống của máy bị đổi.
    /// </summary>
    public long ServerNowMs => _hasClockOffset
        ? Interlocked.Read(ref _anchorServerMs) + (long)Stopwatch.GetElapsedTime(Interlocked.Read(ref _anchorTimestamp)).TotalMilliseconds
        : NowMs();
    public bool IsConnected => !_closed;
    public string? DisconnectReason => _disconnectReason;

    /// <summary>
    /// Lấy bản tin kế tiếp trong hàng đợi (ROSTER, QUESTION, ACK, RESULT, FINISH, ERROR).
    /// Form gọi hàm này trên luồng UI, nên bản tin đến lúc form chưa mở vẫn không bị mất.
    /// </summary>
    public bool TryTakeMessage(out ServerMessage message) => _inbox.TryDequeue(out message!);

    public static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    public static async Task<QuizConnection> OpenAsync(ConnectionSettings settings, bool isHost, CancellationToken cancellationToken = default)
    {
        var connection = new QuizConnection(settings, isHost);
        try
        {
            await connection.OpenCoreAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private async Task OpenCoreAsync(CancellationToken ct)
    {
        var addresses = await Dns.GetHostAddressesAsync(_settings.Host).WaitAsync(ct).ConfigureAwait(false);
        var address = addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)
            ?? throw new InvalidOperationException($"Không tìm thấy địa chỉ IPv4 cho '{_settings.Host}'.");

        using (var connectTimeout = CancellationTokenSource.CreateLinkedTokenSource(ct))
        {
            connectTimeout.CancelAfter(ConnectTimeoutMs);
            try
            {
                await _tcp.ConnectAsync(address, _settings.TcpPort, connectTimeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new TimeoutException($"Hết thời gian kết nối tới server {_settings.Host}:{_settings.TcpPort}.");
            }
        }

        var stream = _tcp.GetStream();
        _reader = new StreamReader(stream, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false, bufferSize: 4096, leaveOpen: true);
        _writer = new StreamWriter(stream, new UTF8Encoding(false), bufferSize: 4096, leaveOpen: true) { NewLine = "\n", AutoFlush = false };

        _udp = new UdpClient(AddressFamily.InterNetwork);
        _udp.Connect(address, _settings.UdpPort);

        _ = Task.Run(ReadLoopAsync);

        object request = IsHost
            ? new CreateRoomRequest(_settings.PlayerName)
            : new JoinRoomRequest(_settings.PlayerName, _settings.RoomCode ?? "");
        await SendLineAsync(request, ct).ConfigureAwait(false);

        try
        {
            await _welcome.Task.WaitAsync(TimeSpan.FromMilliseconds(WelcomeTimeoutMs), ct).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            throw new TimeoutException($"Server {_settings.Host}:{_settings.TcpPort} không trả lời yêu cầu tạo/vào phòng.");
        }

        // Đo chênh lệch đồng hồ ở nền để không làm chậm thao tác vào phòng; định kỳ đo lại khi đang chơi.
        _ = RunClockSyncLoopAsync();
    }

    private async Task ReadLoopAsync()
    {
        string? failure = null;
        try
        {
            while (!_cts.IsCancellationRequested)
            {
                string? line = await _reader!.ReadLineAsync(_cts.Token).ConfigureAwait(false);
                if (line is null)
                {
                    failure = "Server đã đóng kết nối.";
                    break;
                }
                if (string.IsNullOrWhiteSpace(line)) continue;

                var message = ServerMessage.TryParse(line);
                if (message is not null) HandleMessage(message);
            }
        }
        catch (OperationCanceledException) { failure ??= "Đã đóng kết nối."; }
        catch (ObjectDisposedException) { failure ??= "Đã đóng kết nối."; }
        catch (IOException) { failure ??= "Mất kết nối tới server."; }
        catch (Exception ex) { failure ??= "Lỗi kết nối: " + ex.Message; }
        finally
        {
            _closed = true;
            _disconnectReason = failure ?? "Đã đóng kết nối.";
            FailPendingWaiters(new IOException(_disconnectReason));
        }
    }

    private void HandleMessage(ServerMessage message)
    {
        switch (message.Type)
        {
            case MessageTypes.Welcome:
                RoomId = message.RoomId ?? "";
                PlayerId = message.PlayerId ?? "";
                SessionId = message.SessionId ?? "";
                _welcome.TrySetResult(message);
                break;

            case MessageTypes.Pong:
                Volatile.Read(ref _pendingPong)?.TrySetResult(message);
                break;

            case MessageTypes.Ack:
                CompleteAck(message);
                _inbox.Enqueue(message);
                break;

            case MessageTypes.Error when !_welcome.Task.IsCompleted:
                _welcome.TrySetException(new InvalidOperationException(message.Message ?? "Server từ chối yêu cầu."));
                break;

            default:
                _inbox.Enqueue(message);
                break;
        }
    }

    private void CompleteAck(ServerMessage message)
    {
        lock (_waiterLock)
        {
            int index = _ackWaiters.FindIndex(w => w.QuestionId == message.QuestionId && w.Seq == message.Seq);
            if (index < 0) return;
            var waiter = _ackWaiters[index];
            _ackWaiters.RemoveAt(index);
            waiter.Completion.TrySetResult(message);
        }
    }

    private async Task SendLineAsync(object message, CancellationToken ct)
    {
        string json = JsonSerializer.Serialize(message, message.GetType(), ProtocolJson.Options);
        await _writeLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var writer = _writer ?? throw new ObjectDisposedException(nameof(QuizConnection));
            await writer.WriteAsync((json + "\n").AsMemory(), ct).ConfigureAwait(false);
            await writer.FlushAsync(ct).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task RunClockSyncLoopAsync()
    {
        try
        {
            while (!_closed && !_cts.IsCancellationRequested)
            {
                await SyncClockAsync(DefaultClockSamples, _cts.Token).ConfigureAwait(false);
                int delay = _hasClockOffset ? ClockSyncIntervalMs : ClockSyncRetryMs;
                await Task.Delay(delay, _cts.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
    }

    /// <summary>
    /// Lấy nhiều mẫu PING/PONG, ghi RTT từng mẫu và chọn mẫu có RTT nhỏ nhất để ước lượng
    /// độ lệch offset = serverTimeMs - (t0 + t1)/2. Không chặn UI; mẫu lỗi (thiếu PONG) bị bỏ qua.
    /// </summary>
    public async Task SyncClockAsync(int samples = DefaultClockSamples, CancellationToken cancellationToken = default)
    {
        var round = new List<ClockSample>();
        ClockSample? best = null;
        try
        {
            for (int i = 0; i < samples && !_closed; i++)
            {
                try
                {
                    var sample = await PingOnceAsync(cancellationToken).ConfigureAwait(false);
                    round.Add(sample);
                    if (best is null || sample.RttMs < best.RttMs) best = sample;
                }
                catch (TimeoutException) { }
                catch (OperationCanceledException) { return; }
                catch (IOException) { return; }
                catch (ObjectDisposedException) { return; }

                if (i + 1 < samples) await Task.Delay(80, cancellationToken).ConfigureAwait(false);
            }

            if (best is null) return;
            lock (_clockLock) _clockSamples = round.ToArray();
            Interlocked.Exchange(ref _clockOffsetMs, best.OffsetMs);
            Interlocked.Exchange(ref _rttMs, best.RttMs);
            Interlocked.Exchange(ref _anchorServerMs, best.ServerAtReceiveMs);
            Interlocked.Exchange(ref _anchorTimestamp, best.StopwatchTimestamp);
            _hasClockOffset = true;
            Interlocked.Increment(ref _clockRound);
        }
        finally
        {
            _clockSyncFinished = true;
        }
    }

    private async Task<ClockSample> PingOnceAsync(CancellationToken ct)
    {
        var completion = new TaskCompletionSource<ServerMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        Volatile.Write(ref _pendingPong, completion);
        try
        {
            long sentAt = NowMs();
            long sentTimestamp = Stopwatch.GetTimestamp();
            await SendLineAsync(new PingRequest(sentAt), ct).ConfigureAwait(false);
            ServerMessage pong;
            try
            {
                pong = await completion.Task.WaitAsync(TimeSpan.FromMilliseconds(PingTimeoutMs), ct).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                throw new TimeoutException("Server không trả lời PING.");
            }

            long receivedTimestamp = Stopwatch.GetTimestamp();
            long receivedAt = NowMs();
            if (pong.ServerTimeMs is null) throw new IOException("PONG thiếu serverTimeMs.");
            long rtt = Math.Max(0, receivedAt - sentAt);
            long offset = pong.ServerTimeMs.Value - (sentAt + rtt / 2);
            long serverAtReceive = pong.ServerTimeMs.Value + rtt / 2;
            return new ClockSample(rtt, offset, serverAtReceive, receivedAt) { StopwatchTimestamp = receivedTimestamp };
        }
        finally
        {
            Interlocked.CompareExchange(ref _pendingPong, null, completion);
        }
    }

    /// <summary>
    /// Gửi ANSWER qua UDP với seq mới. Nếu chưa có ACK khớp (questionId, seq),
    /// gửi lại cùng seq tối đa 2 lần, cách 250 ms, khi còn trước deadlineMs của server.
    /// </summary>
    public async Task<AnswerSendResult> SendAnswerAsync(string gameId, int questionId, string choice, long deadlineServerMs, CancellationToken ct = default)
    {
        if (_closed) throw new InvalidOperationException("Chưa kết nối tới server.");

        int seq = Interlocked.Increment(ref _seq);
        var datagram = new AnswerDatagram(RoomId, gameId, PlayerId, SessionId, questionId, seq, choice);
        byte[] payload = Encoding.UTF8.GetBytes(ProtocolJson.Serialize(datagram));
        var waiter = new AckWaiter(questionId, seq, new TaskCompletionSource<ServerMessage>(TaskCreationOptions.RunContinuationsAsynchronously));
        lock (_waiterLock) _ackWaiters.Add(waiter);

        int attempts = 0;
        string? transportError = null;
        try
        {
            for (int attempt = 0; attempt <= ProtocolConstants.MaxAnswerRetries; attempt++)
            {
                if (attempt > 0 && ServerNowMs >= deadlineServerMs) break;
                attempts++;
                try
                {
                    await _udp!.SendAsync(payload.AsMemory(), ct).ConfigureAwait(false);
                }
                catch (SocketException ex) { transportError = ex.Message; break; }
                catch (ObjectDisposedException) { transportError = "Kết nối đã đóng."; break; }

                var delay = Task.Delay(ProtocolConstants.RetryDelayMs, ct);
                var finished = await Task.WhenAny(waiter.Completion.Task, delay).ConfigureAwait(false);
                if (finished == waiter.Completion.Task)
                {
                    var ack = await waiter.Completion.Task.ConfigureAwait(false);
                    return new AnswerSendResult(seq, attempts, ack.Status, ack.Reason, null);
                }
                ct.ThrowIfCancellationRequested();
            }
            return new AnswerSendResult(seq, attempts, null, null, transportError);
        }
        finally
        {
            lock (_waiterLock) _ackWaiters.Remove(waiter);
        }
    }

    /// <summary>Gửi LEAVE qua TCP rồi đóng kết nối. Dùng khi người chơi bấm Rời phòng.</summary>
    public async Task LeaveAsync()
    {
        if (_closed || _closingByUser)
        {
            Dispose();
            return;
        }
        _closingByUser = true;
        try
        {
            using var timeout = new CancellationTokenSource(1000);
            await SendLineAsync(new LeaveRequest(), timeout.Token).ConfigureAwait(false);
        }
        catch { }
        Dispose();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _closingByUser = true;
        _closed = true;
        try { _cts.Cancel(); } catch { }
        try { _udp?.Dispose(); } catch { }
        try { _tcp.Close(); } catch { }
        try { _reader?.Dispose(); } catch { }
        try { _writer?.Dispose(); } catch { }
        CancelPendingWaiters();
    }

    private void FailPendingWaiters(Exception error)
    {
        _welcome.TrySetException(error);
        Volatile.Read(ref _pendingPong)?.TrySetException(error);
        lock (_waiterLock)
        {
            foreach (var waiter in _ackWaiters) waiter.Completion.TrySetException(error);
            _ackWaiters.Clear();
        }
    }

    private void CancelPendingWaiters()
    {
        _welcome.TrySetCanceled();
        Volatile.Read(ref _pendingPong)?.TrySetCanceled();
        lock (_waiterLock)
        {
            foreach (var waiter in _ackWaiters) waiter.Completion.TrySetCanceled();
            _ackWaiters.Clear();
        }
    }
}
