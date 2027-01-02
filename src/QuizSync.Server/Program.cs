using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using QuizSync.Game;
using QuizSync.Shared.Protocol;

namespace QuizSync.Server;

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly ConcurrentDictionary<string, Room> Rooms = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, PlayerSession> Sessions = new(StringComparer.Ordinal);
    private static readonly object AuditSync = new();
    private static readonly string AuditPath = Environment.GetEnvironmentVariable("QUIZSYNC_AUDIT_LOG")
        ?? Path.Combine(AppContext.BaseDirectory, "logs", $"m2-tv2-{DateTime.UtcNow:yyyyMMdd}.jsonl");
    private static readonly bool DropFirstAckForTesting = ReadBool("QUIZSYNC_TEST_DROP_FIRST_ACK");
    private static int _firstAckDropped;
    private static readonly QuestionBank Bank = QuestionBank.Load(
        Environment.GetEnvironmentVariable("QUIZSYNC_QUESTIONS")
        ?? Path.Combine(AppContext.BaseDirectory, "Data", "demo.json"));

    private static int TcpPort = ReadPort("QUIZSYNC_TCP_PORT", 9121);
    private static int UdpPort = ReadPort("QUIZSYNC_UDP_PORT", 9122);
    private static int QuestionSeconds = ReadPort("QUIZSYNC_QUESTION_SECONDS", 15);

    public static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        using var tcp = new TcpListener(IPAddress.Any, TcpPort);
        using var udp = new UdpClient(new IPEndPoint(IPAddress.Any, UdpPort));

        tcp.Start();
        Console.WriteLine($"[SERVER] TCP listening 0.0.0.0:{TcpPort}");
        Console.WriteLine($"[SERVER] UDP listening 0.0.0.0:{UdpPort}");
        Console.WriteLine($"[SERVER] Loaded {Bank.Questions.Count} TV4 demo questions.");
        Console.WriteLine("[SERVER] Session IDs are never printed to logs.");
        Console.WriteLine($"[SERVER] Audit log: {AuditPath}");
        if (DropFirstAckForTesting)
            Console.WriteLine("[TEST] First accepted ACK will be suppressed once to exercise TV3 retry.");

        var udpTask = ReceiveUdpLoopAsync(udp);
        while (true)
        {
            TcpClient client;
            try { client = await tcp.AcceptTcpClientAsync(); }
            catch (SocketException) { continue; }

            _ = HandleTcpClientAsync(client);
        }
    }

    private static async Task HandleTcpClientAsync(TcpClient client)
    {
        PlayerSession? session = null;
        try
        {
            client.NoDelay = true;
            var stream = client.GetStream();
            using var reader = new StreamReader(stream, new UTF8Encoding(false), false, 4096, leaveOpen: true);

            while (true)
            {
                var line = await reader.ReadLineAsync();
                if (line is null) break;
                if (string.IsNullOrWhiteSpace(line)) continue;

                // Một TCP connection chỉ đại diện cho một player session.
                // Tránh CREATE/JOIN lần hai làm rò session hoặc đổi identity.
                if (session is not null)
                {
                    await SendAsync(session, new { type = "ERROR", message = "Connection already joined a room" });
                    continue;
                }

                JsonDocument doc;
                try { doc = JsonDocument.Parse(line); }
                catch (JsonException)
                {
                    await SendRawAsync(client, new { type = "ERROR", message = "Invalid JSON" }, session?.SendLock);
                    continue;
                }

                using (doc)
                {
                    var root = doc.RootElement;
                    var type = GetString(root, "type")?.ToUpperInvariant();
                    switch (type)
                    {
                        case "CREATE":
                            session = await CreateRoomAsync(client, root);
                            break;
                        case "JOIN":
                            session = await JoinRoomAsync(client, root);
                            break;
                        case "PING":
                            if (session is null)
                            {
                                await SendRawAsync(client, new { type = "ERROR", message = "Join or create a room before PING" });
                            }
                            else
                            {
                                // Echo clientTimeMs so TV3 can pair each PONG with its PING sample.
                                long? clientTimeMs = root.TryGetProperty("clientTimeMs", out var clientTimeElement)
                                    && clientTimeElement.TryGetInt64(out var clientTimestamp)
                                        ? clientTimestamp
                                        : null;

                                await SendAsync(session, new
                                {
                                    type = "PONG",
                                    clientTimeMs,
                                    serverTimeMs = UtcNowMs()
                                });
                            }
                            break;
                        case "LEAVE":
                            await SendAsync(session, new { type = "LEAVE_ACK", status = "ok" });
                            return;
                        default:
                            await SendAsync(session, new { type = "ERROR", message = "Expected CREATE, JOIN, PING or LEAVE" });
                            break;
                    }
                }
            }
        }
        catch (IOException) { }
        catch (SocketException) { }
        catch (Exception ex)
        {
            Console.WriteLine($"[TCP] Client handler error: {ex.GetType().Name}");
        }
        finally
        {
            if (session is not null) RemoveSession(session);
            try { client.Close(); } catch { }
        }
    }

    private static async Task<PlayerSession?> CreateRoomAsync(TcpClient client, JsonElement root)
    {
        var name = CleanName(GetString(root, "name") ?? GetString(root, "playerName") ?? "Player");
        var roomId = GetString(root, "roomId");
        if (string.IsNullOrWhiteSpace(roomId))
            roomId = RandomCode(6).ToUpperInvariant();

        var room = new Room(roomId);
        if (!Rooms.TryAdd(roomId, room))
        {
            await SendRawAsync(client, new { type = "ERROR", message = "Room already exists", roomId });
            return null;
        }

        var session = NewSession(client, room, name);
        lock (room.Sync)
        {
            room.Players[session.PlayerId] = session;
            room.OwnerPlayerId = session.PlayerId;
        }

        await SendAsync(session, Welcome(session));
        await SendRosterAsync(room);
        Log(session, "CREATE", "-", 0, "room-created");
        return session;
    }

    private static async Task<PlayerSession?> JoinRoomAsync(TcpClient client, JsonElement root)
    {
        var roomId = GetString(root, "roomId") ?? GetString(root, "roomCode");
        var name = CleanName(GetString(root, "name") ?? GetString(root, "playerName") ?? "Player");
        if (string.IsNullOrWhiteSpace(roomId) || !Rooms.TryGetValue(roomId, out var room))
        {
            await SendRawAsync(client, new { type = "ERROR", message = "Room not found", roomId });
            return null;
        }

        PlayerSession? session = null;
        string? rejection = null;
        lock (room.Sync)
        {
            if (room.Finished)
                rejection = "Room already finished";
            else if (room.Starting || room.CurrentQuestion is not null)
                rejection = "Game already started; joining mid-game is not supported";
            else
            {
                session = NewSession(client, room, name);
                room.Players[session.PlayerId] = session;
            }
        }
        if (rejection is not null)
        {
            await SendRawAsync(client, new { type = "ERROR", message = rejection, roomId });
            return null;
        }

        await SendAsync(session!, Welcome(session!));
        await SendRosterAsync(room);
        Log(session!, "JOIN", "-", 0, "joined");

        // Start only once at least two connected players are in the room.
        _ = StartGameIfReadyAsync(room);
        return session;
    }

    private static PlayerSession NewSession(TcpClient client, Room room, string name)
    {
        var playerId = Guid.NewGuid().ToString("N");
        var sessionId = Convert.ToHexString(Guid.NewGuid().ToByteArray()).ToLowerInvariant();
        var session = new PlayerSession(client, room, playerId, sessionId, name);
        Sessions[sessionId] = session;
        return session;
    }

    private static object Welcome(PlayerSession s) => new
    {
        type = "WELCOME",
        roomId = s.Room.RoomId,
        playerId = s.PlayerId,
        sessionId = s.SessionId,
        udpPort = UdpPort,
        serverTimeMs = UtcNowMs()
    };

    private static async Task StartGameIfReadyAsync(Room room)
    {
        lock (room.Sync)
        {
            if (room.Starting || room.Finished || room.Players.Count < 2) return;
            room.Starting = true;
        }

        try
        {
            // Một GameRules duy nhất cho cả trận: tổng điểm phải tích lũy qua mọi câu.
            var gameId = Guid.NewGuid().ToString("N");
            lock (room.Sync)
            {
                if (room.Finished) return;
                room.GameId = gameId;
                room.Game = new GameRules(gameId);
                foreach (var p in room.Players.Values)
                    room.Game.RegisterPlayer(p.PlayerId);
            }

            foreach (var q in Bank.Questions)
            {
                var startAt = UtcNowMs() + 500;
                var deadline = startAt + QuestionSeconds * 1000L;

                lock (room.Sync)
                {
                    if (room.Finished) return;
                    room.CurrentQuestion = q;
                    room.StartAtMs = startAt;
                    room.DeadlineMs = deadline;
                    room.QuestionLocked = false;
                    room.Game.StartQuestion(q.QuestionId, q.CorrectChoice, startAt, deadline);
                }

                var questionMessage = new
                {
                    type = "QUESTION",
                    gameId,
                    questionId = q.QuestionId,
                    text = q.Text,
                    options = q.Options,
                    startAtMs = startAt,
                    deadlineMs = deadline
                };
                await SendRoomAsync(room, questionMessage);
                Console.WriteLine($"[GAME] room={room.RoomId} question={q.QuestionId} starts={startAt} deadline={deadline}");

                var wait = Math.Max(0, deadline - UtcNowMs());
                await Task.Delay((int)Math.Min(wait, int.MaxValue));
                await CloseQuestionAsync(room, q, gameId);

                if (q == Bank.Questions[^1]) break;
                await Task.Delay(1000);
            }

            await FinishRoomAsync(room);
        }
        catch (Exception ex)
        {
            // A failed room is terminal: never leave clients waiting forever or
            // announce a misleading FINISH after a partially processed round.
            PlayerSession[] connected;
            int? failedQuestion;
            lock (room.Sync)
            {
                room.GameFaulted = true;
                room.Finished = true;
                room.QuestionLocked = true;
                failedQuestion = room.CurrentQuestion?.QuestionId;
                connected = room.Players.Values.ToArray();
            }
            Console.WriteLine($"[GAME-ERROR] room={SafeRoom(room.RoomId)} question={failedQuestion?.ToString() ?? "-"} error={ex.GetType().Name}");
            foreach (var player in connected)
                await SendAsync(player, new { type = "ERROR", code = "GAME_FAILED", message = "Game stopped due to a server error. Please create a new room." });
        }
        finally
        {
            lock (room.Sync) room.Starting = false;
        }
    }

    private static async Task ReceiveUdpLoopAsync(UdpClient udp)
    {
        while (true)
        {
            UdpReceiveResult received;
            try { received = await udp.ReceiveAsync(); }
            catch (ObjectDisposedException) { return; }
            catch (SocketException) { continue; }

            var receivedAtMs = UtcNowMs();
            AnswerDatagram? packet;
            try
            {
                packet = JsonSerializer.Deserialize<AnswerDatagram>(received.Buffer, ProtocolJson.Options);
            }
            catch (JsonException)
            {
                Console.WriteLine("[UDP] malformed packet ignored");
                continue;
            }

            if (packet is null || !string.Equals(packet.Type, "ANSWER", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("[UDP] non-ANSWER packet ignored");
                continue;
            }

            if (!Sessions.TryGetValue(packet.SessionId ?? "", out var session))
            {
                // Session không hợp lệ nên không có TCP connection đáng tin để gửi ACK.
                Console.WriteLine($"[UDP] room={SafeRoom(packet.RoomId)} question={packet.QuestionId} player={Short(packet.PlayerId)} seq={packet.Seq} status=invalid-session");
                continue;
            }

            var room = session.Room;
            string status;
            lock (room.Sync)
            {
                if (packet.PlayerId != session.PlayerId || packet.RoomId != room.RoomId)
                    status = ProtocolConstants.StatusInvalid;
                else if (room.CurrentQuestion is null ||
                         packet.GameId != room.GameId ||
                         packet.QuestionId != room.CurrentQuestion.QuestionId)
                    status = ProtocolConstants.StatusInvalid; // Sai ván hoặc câu cũ.
                else if (room.QuestionLocked ||
                         receivedAtMs < room.StartAtMs ||
                         receivedAtMs >= room.DeadlineMs)
                    status = ProtocolConstants.StatusLate; // Câu chưa mở hoặc đã hết hạn/đóng.
                else if (packet.Seq <= 0)
                    status = ProtocolConstants.StatusInvalid;
                else
                {
                    var seqKey = (session.PlayerId, packet.GameId, packet.QuestionId);
                    if (room.LastSeqByPlayerQuestion.TryGetValue(seqKey, out var lastSeq))
                    {
                        if (packet.Seq < lastSeq)
                            status = ProtocolConstants.StatusInvalid; // Seq giảm
                        else if (packet.Seq == lastSeq)
                            status = ProtocolConstants.StatusDuplicate; // cùng Seq gửi lại
                        else
                            status = room.Game.SubmitAnswer(packet, receivedAtMs); // GameRules từ chối đáp án thứ hai/question
                    }
                    else
                    {
                        status = room.Game.SubmitAnswer(packet, receivedAtMs);
                        if (status == ProtocolConstants.StatusAccepted)
                            room.LastSeqByPlayerQuestion[seqKey] = packet.Seq;
                    }
                }
            }

            Log(session, packet.QuestionId.ToString(), packet.PlayerId, packet.Seq, status);
            WriteAudit("udp_answer", room.RoomId, packet.QuestionId.ToString(), packet.PlayerId,
                packet.Seq, status, receivedAtMs, packet.Choice);

            // Chỉ bật trong buổi nghiệm thu: bỏ ACK đầu tiên của một ANSWER đã được nhận.
            // Server vẫn ghi nhận đáp án; lần retry cùng seq sẽ nhận ACK duplicate.
            if (status == ProtocolConstants.StatusAccepted && DropFirstAckForTesting &&
                Interlocked.CompareExchange(ref _firstAckDropped, 1, 0) == 0)
            {
                Console.WriteLine($"[TEST] ACK intentionally dropped room={SafeRoom(room.RoomId)} question={packet.QuestionId} player={Short(packet.PlayerId)} seq={packet.Seq}");
                WriteAudit("ack_suppressed_test", room.RoomId, packet.QuestionId.ToString(), packet.PlayerId,
                    packet.Seq, status, receivedAtMs, packet.Choice);
                continue;
            }

            await SendAsync(session, new
            {
                type = "ACK",
                questionId = packet.QuestionId,
                seq = packet.Seq,
                status,
                serverReceivedAtMs = receivedAtMs
            });
            WriteAudit("ack_sent", room.RoomId, packet.QuestionId.ToString(), packet.PlayerId,
                packet.Seq, status, receivedAtMs, packet.Choice);
        }
    }

    private static async Task CloseQuestionAsync(Room room, DemoQuestion question, string gameId)
    {
        List<PlayerResult> results;
        PlayerSession[] players;
        lock (room.Sync)
        {
            if (room.GameId != gameId || room.QuestionLocked) return;
            results = room.Game.CloseQuestion(UtcNowMs()).ToList();
            room.QuestionLocked = true;
            // Snapshot while holding the room lock. Disconnect may remove players
            // while RESULT messages are being sent, but cannot invalidate iteration.
            players = room.Players.Values.ToArray();
        }

        foreach (var player in players)
        {
            var r = results.FirstOrDefault(x => x.PlayerId == player.PlayerId);
            var choice = r?.YourChoice;
            var correct = r?.Correct ?? false;
            var roundScore = r?.RoundScore ?? 0;
            await SendAsync(player, new
            {
                type = "RESULT",
                gameId,
                questionId = question.QuestionId,
                yourChoice = choice,
                correctChoice = r?.CorrectChoice ?? question.CorrectChoice,
                correct,
                roundScore,
                score = r?.TotalScore ?? 0,
                explanation = string.IsNullOrWhiteSpace(question.Explanation) ? null : question.Explanation
            });
            int answerSeq;
            lock (room.Sync)
                answerSeq = room.LastSeqByPlayerQuestion.TryGetValue((player.PlayerId, gameId, question.QuestionId), out var seq) ? seq : 0;
            Log(player, question.QuestionId.ToString(), player.PlayerId, answerSeq, correct ? "correct" : "incorrect/no-answer");
            WriteAudit("result", room.RoomId, question.QuestionId.ToString(), player.PlayerId,
                answerSeq, correct ? "correct" : "incorrect/no-answer", UtcNowMs(), choice,
                roundScore, r?.TotalScore ?? 0, correct);
        }
    }

    private static async Task FinishRoomAsync(Room room)
    {
        List<object> ranking;
        lock (room.Sync)
        {
            if (room.GameFaulted) return;
            room.Finished = true;
            ranking = GameRanking.Calculate(room.Game.GetScores())
                .Select(r => (object)new
                {
                    rank = r.Rank,
                    playerId = r.PlayerId,
                    name = room.Players.TryGetValue(r.PlayerId, out var player) ? player.Name : r.PlayerId,
                    score = r.Score
                }).ToList();
        }
        await SendRoomAsync(room, new { type = "FINISH", roomId = room.RoomId, ranking });
    }

    private static async Task SendRosterAsync(Room room)
    {
        object roster;
        lock (room.Sync)
            roster = new { type = "ROSTER", roomId = room.RoomId, players = room.Players.Values.Select(p => new { playerId = p.PlayerId, name = p.Name }).ToArray() };
        await SendRoomAsync(room, roster);
    }

    private static async Task SendRoomAsync(Room room, object message)
    {
        PlayerSession[] players;
        lock (room.Sync) players = room.Players.Values.ToArray();
        foreach (var p in players) await SendAsync(p, message);
    }

    private static async Task SendAsync(PlayerSession? session, object message)
    {
        if (session is null) return;
        await SendRawAsync(session.Client, message, session.SendLock);
    }

    private static async Task SendRawAsync(TcpClient client, object message, SemaphoreSlim? sendLock = null)
    {
        if (!client.Connected) return;
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message, JsonOptions) + "\n");
        if (sendLock is not null) await sendLock.WaitAsync();
        try
        {
            await client.GetStream().WriteAsync(bytes);
            await client.GetStream().FlushAsync();
        }
        catch (IOException) { }
        catch (SocketException) { }
        catch (ObjectDisposedException) { }
        finally { sendLock?.Release(); }
    }

    private static void RemoveSession(PlayerSession session)
    {
        Sessions.TryRemove(session.SessionId, out _);
        var room = session.Room;
        lock (room.Sync) room.Players.Remove(session.PlayerId);
        Log(session, "-", session.PlayerId, 0, "disconnected");
        _ = SendRosterAsync(room);
        // Do not stop the room/game because one TCP client disconnected.
    }

    private static void Log(PlayerSession s, string questionId, string playerId, int seq, string status)
    {
        Console.WriteLine($"[LOG] at={UtcNowMs()} room={SafeRoom(s.Room.RoomId)} question={questionId} player={Short(playerId)} seq={seq} status={status}");
    }

    /// <summary>Ghi log JSONL để đối chiếu UDP, ACK và điểm RESULT; không lưu sessionId.</summary>
    private static void WriteAudit(
        string eventName, string roomId, string questionId, string playerId, int seq,
        string status, long? serverTimeMs = null, string? choice = null,
        int? roundScore = null, int? totalScore = null, bool? correct = null)
    {
        try
        {
            var entry = new
            {
                timestampUtc = DateTimeOffset.UtcNow.ToString("O"),
                eventName,
                room = SafeRoom(roomId),
                questionId,
                player = Short(playerId),
                seq,
                status,
                serverTimeMs,
                choice,
                roundScore,
                totalScore,
                correct
            };
            string line = JsonSerializer.Serialize(entry, JsonOptions) + Environment.NewLine;
            lock (AuditSync)
            {
                string? directory = Path.GetDirectoryName(AuditPath);
                if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
                File.AppendAllText(AuditPath, line, new UTF8Encoding(false));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"[AUDIT-ERROR] Could not write audit log: {ex.GetType().Name}");
        }
    }

    private static bool ReadBool(string name)
    {
        string? raw = Environment.GetEnvironmentVariable(name);
        return string.Equals(raw, "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(raw, "yes", StringComparison.OrdinalIgnoreCase)
            || bool.TryParse(raw, out var value) && value;
    }

    private static string Short(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "-" : value.Length <= 8 ? value : value[..8];

    private static string SafeRoom(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "-" : new string(value.Trim().Take(16).Where(c => !char.IsControl(c)).ToArray());

    private static string? GetString(JsonElement root, string name) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() : null;

    private static string CleanName(string name) => new string(name.Trim().Take(24).Where(c => !char.IsControl(c)).ToArray()) is { Length: > 0 } n ? n : "Player";
    private static long UtcNowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    private static string RandomCode(int length) => Guid.NewGuid().ToString("N")[..length];
    private static int ReadPort(string env, int fallback) => int.TryParse(Environment.GetEnvironmentVariable(env), out var n) && n is > 0 and <= 65535 ? n : fallback;
}

internal sealed class Room(string roomId)
{
    public string RoomId { get; } = roomId;
    public object Sync { get; } = new();
    public Dictionary<string, PlayerSession> Players { get; } = new();
    public Dictionary<(string PlayerId, string GameId, int QuestionId), int> LastSeqByPlayerQuestion { get; } = new();
    public string OwnerPlayerId { get; set; } = "";
    public bool Starting { get; set; }
    public bool Finished { get; set; }
    public bool GameFaulted { get; set; }
    public string GameId { get; set; } = "";
    public DemoQuestion? CurrentQuestion { get; set; }
    public long StartAtMs { get; set; }
    public long DeadlineMs { get; set; }
    public bool QuestionLocked { get; set; } = true;
    // Placeholder hợp lệ cho đến khi game thật được khởi tạo.
    public GameRules Game { get; set; } = new("waiting-room-game");
}

internal sealed class PlayerSession(TcpClient client, Room room, string playerId, string sessionId, string name)
{
    public TcpClient Client { get; } = client;
    public Room Room { get; } = room;
    public string PlayerId { get; } = playerId;
    public string SessionId { get; } = sessionId;
    public string Name { get; } = name;
    public SemaphoreSlim SendLock { get; } = new(1, 1);
}

internal sealed class DemoQuestion
{
    public int QuestionId { get; set; }
    public string Text { get; set; } = "";
    public Dictionary<string, string> Options { get; set; } = new();
    public string CorrectChoice { get; set; } = "";
    public string Explanation { get; set; } = "";
}

internal sealed class QuestionBank
{
    public List<DemoQuestion> Questions { get; } = new();

    public static QuestionBank Load(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("TV4 demo.json was not found. Set QUIZSYNC_QUESTIONS to its full path.", path);

        var bank = JsonSerializer.Deserialize<QuestionBankDto>(File.ReadAllText(path), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (bank?.Questions is null || bank.Questions.Count == 0)
            throw new InvalidDataException("demo.json must contain a non-empty questions array.");

        var result = new QuestionBank();
        var questionIds = new HashSet<int>();
        foreach (var q in bank.Questions)
        {
            if (q.QuestionId <= 0 || !questionIds.Add(q.QuestionId) || string.IsNullOrWhiteSpace(q.Text) ||
                q.Options is null || !"ABCD".All(c => q.Options.ContainsKey(c.ToString())) ||
                q.CorrectChoice is null || !"ABCD".Contains(q.CorrectChoice) || q.CorrectChoice.Length != 1)
                throw new InvalidDataException($"Invalid or duplicate demo question id={q.QuestionId}");
            result.Questions.Add(new DemoQuestion
            {
                QuestionId = q.QuestionId,
                Text = q.Text,
                Options = q.Options,
                CorrectChoice = q.CorrectChoice,
                Explanation = q.Explanation ?? ""
            });
        }
        return result;
    }

    private sealed class QuestionBankDto
    {
        public List<QuestionDto>? Questions { get; set; }
    }
    private sealed class QuestionDto
    {
        public int QuestionId { get; set; }
        public string? Text { get; set; }
        public Dictionary<string, string>? Options { get; set; }
        public string? CorrectChoice { get; set; }
        public string? Explanation { get; set; }
    }
}
