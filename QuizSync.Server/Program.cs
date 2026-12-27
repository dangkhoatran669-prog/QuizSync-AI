using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace QuizSync.Server;

internal sealed class PlayerSession
{
    public string PlayerId { get; } = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
    public string Name { get; init; } = "Player";
    public string SessionToken { get; } = Guid.NewGuid().ToString("N");
    public string RoomCode { get; init; } = "";
    public int Score { get; set; }
    public TcpClient Client { get; init; } = null!;
    public StreamWriter Writer { get; init; } = null!;
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public async Task SendManyAsync(params object[] messages)
    {
        await _sendLock.WaitAsync();
        try
        {
            foreach (var message in messages)
            {
                string json = JsonSerializer.Serialize(message);
                await Writer.WriteLineAsync(json);
            }
            await Writer.FlushAsync();
        }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
        finally { _sendLock.Release(); }
    }
}

internal sealed class RoomState(string roomCode)
{
    public string RoomCode { get; } = roomCode;
    public string GameId { get; set; } = "";
    public SampleQuestion? CurrentQuestion { get; set; }
    public long StartAtMs { get; set; }
    public long DeadlineMs { get; set; }
    public ConcurrentDictionary<string, PlayerSession> Players { get; } = new();
    public object SyncRoot { get; } = new();
    public HashSet<(string GameId, string PlayerId, int QuestionId)> Graded { get; } = [];
}

internal static class Program
{
    private static readonly ConcurrentDictionary<string, RoomState> Rooms = new();
    private static readonly ConcurrentDictionary<string, PlayerSession> Sessions = new();
    private static readonly Game GameEngine = new();
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    // Câu hỏi mẫu từ [M1-TV4] Bàn giao mẫu và thử AI #4 (questionId = 2).
    private static readonly SampleQuestion SampleQ1 = new(
        2,
        "Giao thức nào được QuizSync sử dụng để quản lý phòng?",
        ["A. UDP", "B. DNS", "C. TCP", "D. HTTP"],
        "C",
        "TCP được sử dụng để quản lý phòng.");

    public static async Task Main(string[] args)
    {
        int tcpPort = ParsePort(args, 0, 9121);
        int udpPort = ParsePort(args, 1, 9122);
        if (tcpPort == udpPort) throw new ArgumentException("TCP và UDP cần dùng cổng cấu hình riêng.");

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
        Console.WriteLine($"[SERVER] TCP 0.0.0.0:{tcpPort} | UDP 0.0.0.0:{udpPort}");
        Console.WriteLine("[SERVER] Nhấn Ctrl+C để dừng.");

        var tcpTask = RunTcpServerAsync(tcpPort, cts.Token);
        var udpTask = RunUdpServerAsync(udpPort, cts.Token);
        await Task.WhenAll(tcpTask, udpTask);
    }

    private static int ParsePort(string[] args, int index, int fallback)
    {
        if (args.Length <= index) return fallback;
        return int.TryParse(args[index], out int port) && port is > 0 and <= 65535
            ? port : throw new ArgumentException($"Cổng không hợp lệ: {args[index]}");
    }

    private static async Task RunTcpServerAsync(int port, CancellationToken ct)
    {
        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        using var registration = ct.Register(listener.Stop);
        try
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient client;
                try { client = await listener.AcceptTcpClientAsync(ct); }
                catch (OperationCanceledException) { break; }
                catch (SocketException) when (ct.IsCancellationRequested) { break; }
                _ = HandleTcpClientAsync(client);
            }
        }
        finally { listener.Stop(); }
    }

    private static async Task HandleTcpClientAsync(TcpClient client)
    {
        string remote = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
        PlayerSession? player = null;
        Console.WriteLine($"[TCP] CONNECT remote={remote}");
        try
        {
            client.NoDelay = true;
            using NetworkStream stream = client.GetStream();
            using var reader = new StreamReader(stream, new UTF8Encoding(false));
            using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };

            while (true)
            {
                string? line = await reader.ReadLineAsync();
                if (line == null) break;
                if (string.IsNullOrWhiteSpace(line)) continue;

                JsonDocument doc;
                try { doc = JsonDocument.Parse(line); }
                catch (JsonException)
                {
                    await writer.WriteLineAsync(JsonSerializer.Serialize(new { type = "ERROR", message = "INVALID_JSON" }));
                    continue;
                }

                using (doc)
                {
                    JsonElement root = doc.RootElement;
                    string type = GetString(root, "type").ToUpperInvariant();
                    switch (type)
                    {
                        case "CREATE":
                        {
                            if (player != null) { await SendErrorAsync(writer, "ALREADY_IN_ROOM"); break; }
                            string name = NormalizeName(GetString(root, "name"));
                            string code = CreateRoomCode();
                            var room = new RoomState(code);
                            if (!Rooms.TryAdd(code, room)) { await SendErrorAsync(writer, "ROOM_CREATE_FAILED"); break; }
                            player = AddPlayer(room, name, client, writer);
                            await player.SendManyAsync(Welcome(player), BuildRoster(room));
                            LogRoom("CREATE", player, room);
                            break;
                        }
                        case "JOIN":
                        {
                            if (player != null) { await SendErrorAsync(writer, "ALREADY_IN_ROOM"); break; }
                            string code = GetString(root, "roomCode").Trim().ToUpperInvariant();
                            if (!Rooms.TryGetValue(code, out var room)) { await SendErrorAsync(writer, "ROOM_NOT_FOUND"); break; }
                            string name = NormalizeName(GetString(root, "name"));
                            player = AddPlayer(room, name, client, writer);
                            await player.SendManyAsync(Welcome(player), BuildRoster(room));
                            await BroadcastRosterAsync(room);
                            LogRoom("JOIN", player, room);

                            bool shouldStart;
                            lock (room.SyncRoot) shouldStart = room.Players.Count >= 2 && room.CurrentQuestion == null;
                            if (shouldStart) await StartQuestionAsync(room, SampleQ1);
                            else if (room.CurrentQuestion is { } existing)
                                await player.SendManyAsync(ToQuestionMessage(room, existing));
                            break;
                        }
                        case "PING":
                        {
                            long clientTime = root.TryGetProperty("clientTimeMs", out var ts) && ts.TryGetInt64(out long parsed) ? parsed : 0;
                            var pong = new PongMsg("PONG", clientTime, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                            if (player != null) await player.SendManyAsync(pong);
                            else await writer.WriteLineAsync(JsonSerializer.Serialize(pong));
                            break;
                        }
                        case "START":
                        {
                            if (player == null || !Rooms.TryGetValue(player.RoomCode, out var room)) { await SendErrorAsync(writer, "NOT_IN_ROOM"); break; }
                            if (room.Players.Count < 2) { await SendErrorAsync(writer, "WAITING_FOR_PLAYER"); break; }
                            await StartQuestionAsync(room, SampleQ1);
                            break;
                        }
                        case "FINISH":
                            if (player != null && Rooms.TryGetValue(player.RoomCode, out var finishRoom))
                                await BroadcastFinishAsync(finishRoom);
                            break;
                        case "LEAVE":
                            Console.WriteLine($"[TCP] LEAVE player={player?.Name ?? "unknown"}");
                            return;
                        default:
                            await SendErrorAsync(writer, "UNKNOWN_COMMAND");
                            break;
                    }
                }
            }
        }
        catch (IOException) { Console.WriteLine($"[TCP] DISCONNECT remote={remote}"); }
        catch (SocketException ex) { Console.WriteLine($"[TCP] SOCKET remote={remote} error={ex.SocketErrorCode}"); }
        catch (Exception ex) { Console.WriteLine($"[TCP] ERROR remote={remote} message={ex.Message}"); }
        finally
        {
            if (player != null) RemovePlayer(player);
            client.Dispose();
        }
    }

    private static PlayerSession AddPlayer(RoomState room, string name, TcpClient client, StreamWriter writer)
    {
        var player = new PlayerSession { Name = name, RoomCode = room.RoomCode, Client = client, Writer = writer };
        room.Players[player.PlayerId] = player;
        Sessions[player.SessionToken] = player;
        return player;
    }

    private static void RemovePlayer(PlayerSession player)
    {
        Sessions.TryRemove(player.SessionToken, out _);
        if (!Rooms.TryGetValue(player.RoomCode, out var room)) return;
        room.Players.TryRemove(player.PlayerId, out _);
        Console.WriteLine($"[ROOM] LEAVE room={room.RoomCode} player={player.Name} playerId={player.PlayerId} remaining={room.Players.Count}");
        if (room.Players.IsEmpty) Rooms.TryRemove(room.RoomCode, out _);
        else _ = BroadcastRosterAsync(room);
    }

    private static WelcomeMsg Welcome(PlayerSession p) =>
        new("WELCOME", p.RoomCode, p.PlayerId, p.Name, p.SessionToken);

    private static RosterMsg BuildRoster(RoomState room) => new(
        "ROSTER", room.RoomCode,
        room.Players.Values.Select(p => new RosterPlayer(p.PlayerId, p.Name, p.Score)).ToList());

    private static async Task BroadcastRosterAsync(RoomState room)
    {
        var msg = BuildRoster(room);
        await Task.WhenAll(room.Players.Values.Select(p => p.SendManyAsync(msg)));
    }

    private static async Task StartQuestionAsync(RoomState room, SampleQuestion question)
    {
        QuestionMsg message;
        lock (room.SyncRoot)
        {
            // Chỉ một yêu cầu được quyền mở câu đầu tiên của phòng.
            // Ngăn hai JOIN gần như đồng thời phát hai gameId khác nhau.
            if (room.CurrentQuestion != null) return;
            room.GameId = $"G-{Guid.NewGuid():N}"[..8].ToUpperInvariant();
            room.CurrentQuestion = question;
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            room.StartAtMs = now + 1000;
            room.DeadlineMs = now + 16000;
            room.Graded.Clear();
            message = ToQuestionMessage(room, question);
        }
        Console.WriteLine($"[GAME] QUESTION room={room.RoomCode} qId={question.QuestionId} players={room.Players.Count} start={message.StartAtMs} deadline={message.DeadlineMs}");
        await Task.WhenAll(room.Players.Values.Select(p => p.SendManyAsync(message)));
    }

    private static QuestionMsg ToQuestionMessage(RoomState room, SampleQuestion q) =>
        new("QUESTION", room.GameId, q.QuestionId, q.Text, q.Choices, room.StartAtMs, room.DeadlineMs);

    private static async Task BroadcastFinishAsync(RoomState room)
    {
        var leaderboard = room.Players.Values.OrderByDescending(p => p.Score)
            .Select(p => new RosterPlayer(p.PlayerId, p.Name, p.Score)).ToList();
        await Task.WhenAll(room.Players.Values.Select(p => p.SendManyAsync(new FinishMsg("FINISH", room.GameId, leaderboard))));
    }

    private static async Task RunUdpServerAsync(int port, CancellationToken ct)
    {
        using var udp = new UdpClient(new IPEndPoint(IPAddress.Any, port));
        while (!ct.IsCancellationRequested)
        {
            UdpReceiveResult packet;
            try { packet = await udp.ReceiveAsync(ct); }
            catch (OperationCanceledException) { break; }
            _ = ProcessUdpPacketAsync(packet.Buffer, packet.RemoteEndPoint);
        }
    }

    private static async Task ProcessUdpPacketAsync(byte[] bytes, IPEndPoint remote)
    {
        UdpAnswerPacket? packet;
        try { packet = JsonSerializer.Deserialize<UdpAnswerPacket>(bytes, JsonOptions); }
        catch (JsonException) { Console.WriteLine($"[UDP] INVALID_JSON remote={remote}"); return; }
        if (packet == null || !string.Equals(packet.Type, "ANSWER", StringComparison.OrdinalIgnoreCase)) return;

        if (string.IsNullOrWhiteSpace(packet.SessionToken) || !Sessions.TryGetValue(packet.SessionToken, out var player))
        {
            Console.WriteLine($"[UDP] INVALID_SESSION qId={packet.QuestionId} seq={packet.Seq} remote={remote} token=***");
            return; // Không có phiên đáng tin cậy để gửi ACK về TCP.
        }

        string packetRoomCode = (packet.RoomCode ?? "").Trim();
        if (!Rooms.TryGetValue(packetRoomCode.ToUpperInvariant(), out var room) ||
            !string.Equals(player.RoomCode, packetRoomCode, StringComparison.OrdinalIgnoreCase) ||
            !room.Players.ContainsKey(player.PlayerId))
        {
            await player.SendManyAsync(new AckMsg("ACK", packet.GameId, packet.QuestionId, packet.Seq, "invalid"));
            LogAnswer(player, packet, "invalid", "-");
            return;
        }

        AckMsg ack;
        ResultMsg? result = null;
        string logStatus;
        lock (room.SyncRoot)
        {
            if (!room.Players.TryGetValue(player.PlayerId, out var activePlayer) || !ReferenceEquals(activePlayer, player))
            {
                logStatus = "invalid";
                ack = new AckMsg("ACK", packet.GameId, packet.QuestionId, packet.Seq, logStatus);
            }
            else if (room.CurrentQuestion == null || room.GameId != packet.GameId || room.CurrentQuestion.QuestionId != packet.QuestionId)
            {
                logStatus = "invalid";
                ack = new AckMsg("ACK", packet.GameId, packet.QuestionId, packet.Seq, logStatus);
            }
            else
            {
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (now < room.StartAtMs || now >= room.DeadlineMs)
                {
                    logStatus = "late";
                    ack = new AckMsg("ACK", packet.GameId, packet.QuestionId, packet.Seq, logStatus);
                }
                else if (packet.Seq <= 0 || string.IsNullOrWhiteSpace(packet.Choice) || packet.Choice.Length != 1 || !"ABCD".Contains(char.ToUpperInvariant(packet.Choice[0])))
                {
                    logStatus = "invalid";
                    ack = new AckMsg("ACK", packet.GameId, packet.QuestionId, packet.Seq, logStatus);
                }
                else if (room.Graded.Contains((packet.GameId, player.PlayerId, packet.QuestionId)))
                {
                    logStatus = "duplicate";
                    ack = new AckMsg("ACK", packet.GameId, packet.QuestionId, packet.Seq, logStatus);
                }
                else
                {
                    // Thêm khóa và chấm điểm trong cùng lock: không thể cộng điểm hai lần do UDP đồng thời.
                    room.Graded.Add((packet.GameId, player.PlayerId, packet.QuestionId));
                    result = GameEngine.Grade(room.CurrentQuestion, packet.Choice, player.Score, room.GameId);
                    player.Score = result.TotalScore;
                    logStatus = "accepted";
                    ack = new AckMsg("ACK", packet.GameId, packet.QuestionId, packet.Seq, logStatus);
                }
            }
        }

        if (result == null) await player.SendManyAsync(ack);
        else await player.SendManyAsync(ack, result);
        LogAnswer(player, packet, logStatus, result?.Result ?? "-");
    }

    private static void LogAnswer(PlayerSession player, UdpAnswerPacket packet, string status, string result) =>
        Console.WriteLine($"[UDP] qId={packet.QuestionId} player={player.Name} playerId={player.PlayerId} seq={packet.Seq} choice={packet.Choice} status={status} result={result} token=***");

    private static string GetString(JsonElement root, string property) =>
        root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? "" : "";

    private static string NormalizeName(string name) =>
        string.IsNullOrWhiteSpace(name) ? "Player" : name.Trim()[..Math.Min(name.Trim().Length, 24)];

    private static string CreateRoomCode()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        string code;
        do { code = new string(Enumerable.Range(0, 4).Select(_ => chars[Random.Shared.Next(chars.Length)]).ToArray()); }
        while (Rooms.ContainsKey(code));
        return code;
    }

    private static Task SendErrorAsync(StreamWriter writer, string message) =>
        writer.WriteLineAsync(JsonSerializer.Serialize(new { type = "ERROR", message }));

    private static void LogRoom(string action, PlayerSession p, RoomState room) =>
        Console.WriteLine($"[ROOM] {action} room={room.RoomCode} player={p.Name} playerId={p.PlayerId} count={room.Players.Count} token=***");
}
