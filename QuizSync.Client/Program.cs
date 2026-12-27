using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace QuizSync.Client;

internal sealed class UdpAnswerPacket
{
    [JsonPropertyName("type")] public string Type { get; init; } = "ANSWER";
    [JsonPropertyName("roomCode")] public string RoomCode { get; init; } = "";
    [JsonPropertyName("gameId")] public string GameId { get; init; } = "";
    [JsonPropertyName("sessionToken")] public string SessionToken { get; init; } = "";
    [JsonPropertyName("questionId")] public int QuestionId { get; init; }
    [JsonPropertyName("choice")] public string Choice { get; init; } = "";
    [JsonPropertyName("seq")] public int Seq { get; init; }
}

internal sealed class ClientState
{
    public readonly object Sync = new();
    public string Name = "Player";
    public string RoomCode = "";
    public string PlayerId = "";
    public string SessionToken = "";
    public string GameId = "";
    public int QuestionId;
    public long StartAtMs;
    public long DeadlineMs;
    public int LastSeq;
    public string LastChoice = "";
    public bool Joined;
}

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        string host = args.Length > 0 ? args[0] : "127.0.0.1";
        int tcpPort = ParsePort(args, 1, 9121);
        int udpPort = ParsePort(args, 2, 9122);

        try
        {
            await RunClientAsync(host, tcpPort, udpPort);
            return 0;
        }
        catch (SocketException ex)
        {
            Console.WriteLine($"[CLIENT] Không kết nối được Server {host}:{tcpPort}. Kiểm tra Server, IP, cổng và Firewall. ({ex.SocketErrorCode})");
            return 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CLIENT] Lỗi: {ex.Message}");
            return 1;
        }
    }

    private static int ParsePort(string[] args, int index, int fallback)
    {
        if (args.Length <= index) return fallback;
        return int.TryParse(args[index], out int port) && port is > 0 and <= 65535
            ? port : throw new ArgumentException($"Cổng không hợp lệ: {args[index]}");
    }

    private static async Task RunClientAsync(string host, int tcpPort, int udpPort)
    {
        Console.WriteLine($"[CLIENT] Server={host} | TCP={tcpPort} | UDP={udpPort}");
        using var tcp = new TcpClient { NoDelay = true };
        await tcp.ConnectAsync(host, tcpPort);
        using NetworkStream stream = tcp.GetStream();
        using var reader = new StreamReader(stream, new UTF8Encoding(false));
        using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
        using var udp = new UdpClient();
        using var cts = new CancellationTokenSource();
        var state = new ClientState();
        string? logPath = null;
        StreamWriter? logWriter = null;

        void Log(string message)
        {
            string line = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
            Console.WriteLine(line);
            if (logWriter != null)
            {
                lock (logWriter) { logWriter.WriteLine(line); logWriter.Flush(); }
            }
        }

        var readTask = Task.Run(async () =>
        {
            try
            {
                while (!cts.IsCancellationRequested)
                {
                    string? line = await reader.ReadLineAsync(cts.Token);
                    if (line == null) { Log("[TCP] Server đóng kết nối."); break; }
                    HandleServerMessage(line, state, Log);
                }
            }
            catch (OperationCanceledException) { }
            catch (IOException ex) { Log($"[TCP] Mất kết nối: {ex.Message}"); }
        });

        Console.Write("Tên người chơi mô phỏng: ");
        string name = (Console.ReadLine() ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name)) name = "Player";
        lock (state.Sync) state.Name = name;
        logPath = $"client_{SafeFileName(name)}_log.txt";
        logWriter = new StreamWriter(logPath, append: false, new UTF8Encoding(false));
        Log($"Bắt đầu phiên client name={name}; token sẽ được che trong log.");

        Console.Write("Chọn [1] Tạo phòng hoặc [2] Vào phòng: ");
        string mode = (Console.ReadLine() ?? "1").Trim();
        if (mode == "2")
        {
            Console.Write("Mã phòng: ");
            string roomCode = (Console.ReadLine() ?? "").Trim().ToUpperInvariant();
            await writer.WriteLineAsync(JsonSerializer.Serialize(new { type = "JOIN", name, roomCode }));
        }
        else
        {
            await writer.WriteLineAsync(JsonSerializer.Serialize(new { type = "CREATE", name }));
        }

        PrintHelp();
        try
        {
            while (tcp.Connected && !cts.IsCancellationRequested)
            {
                Console.Write("quiz> ");
                string? input = Console.ReadLine();
                if (input == null) break;
                string[] parts = input.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;

                switch (parts[0].ToLowerInvariant())
                {
                    case "help": PrintHelp(); break;
                    case "ping":
                        await writer.WriteLineAsync(JsonSerializer.Serialize(new { type = "PING", clientTimeMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }));
                        break;
                    case "start":
                        await writer.WriteLineAsync(JsonSerializer.Serialize(new { type = "START" }));
                        break;
                    case "ans":
                    {
                        if (parts.Length < 2) { Console.WriteLine("Cú pháp: ans A|B|C|D [seq]"); break; }
                        string choice = parts[1].ToUpperInvariant();
                        if (choice.Length != 1 || !"ABCD".Contains(choice[0])) { Console.WriteLine("Đáp án chỉ được là A, B, C hoặc D."); break; }
                        string roomCode, gameId, token;
                        int questionId, seq;
                        long startAt, deadline;
                        lock (state.Sync)
                        {
                            if (!state.Joined || string.IsNullOrEmpty(state.GameId)) { Console.WriteLine("Chưa vào phòng hoặc chưa nhận câu hỏi."); break; }
                            roomCode = state.RoomCode; gameId = state.GameId; token = state.SessionToken;
                            questionId = state.QuestionId; startAt = state.StartAtMs; deadline = state.DeadlineMs;
                            seq = parts.Length > 2 && int.TryParse(parts[2], out int supplied) ? supplied : state.LastSeq + 1;
                            state.LastSeq = seq; state.LastChoice = choice;
                        }
                        if (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() < startAt || DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() >= deadline)
                        { Console.WriteLine("Ngoài thời gian trả lời của câu hỏi."); break; }
                        if (seq <= 0) { Console.WriteLine("seq phải lớn hơn 0."); break; }
                        var packet = new UdpAnswerPacket { RoomCode = roomCode, GameId = gameId, SessionToken = token, QuestionId = questionId, Choice = choice, Seq = seq };
                        byte[] data = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(packet));
                        await udp.SendAsync(data, data.Length, host, udpPort);
                        Log($"[UDP SENT] qId={questionId} player={name} seq={seq} choice={choice} token=***");
                        break;
                    }
                    case "dup":
                    {
                        string choice, roomCode, gameId, token; int qId, seq;
                        lock (state.Sync)
                        {
                            if (state.LastSeq <= 0 || string.IsNullOrEmpty(state.SessionToken)) { Console.WriteLine("Chưa có đáp án để gửi lại."); break; }
                            choice = state.LastChoice; roomCode = state.RoomCode; gameId = state.GameId;
                            token = state.SessionToken; qId = state.QuestionId; seq = state.LastSeq;
                        }
                        byte[] data = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new UdpAnswerPacket { RoomCode = roomCode, GameId = gameId, SessionToken = token, QuestionId = qId, Choice = choice, Seq = seq }));
                        await udp.SendAsync(data, data.Length, host, udpPort);
                        Log($"[UDP SENT DUPLICATE] qId={qId} player={name} seq={seq} choice={choice} token=***");
                        break;
                    }
                    case "finish":
                        await writer.WriteLineAsync(JsonSerializer.Serialize(new { type = "FINISH" }));
                        break;
                    case "leave":
                        await writer.WriteLineAsync(JsonSerializer.Serialize(new { type = "LEAVE" }));
                        cts.Cancel();
                        return;
                    case "quit":
                        await writer.WriteLineAsync(JsonSerializer.Serialize(new { type = "LEAVE" }));
                        cts.Cancel();
                        return;
                    default: Console.WriteLine("Lệnh không hợp lệ. Gõ help để xem hướng dẫn."); break;
                }
            }
        }
        finally
        {
            cts.Cancel();
            try { await readTask; } catch { }
            if (logWriter != null)
            {
                await logWriter.FlushAsync();
                await logWriter.DisposeAsync();
                Console.WriteLine($"[CLIENT] Đã lưu log: {Path.GetFullPath(logPath!)}");
            }
        }
    }

    private static void HandleServerMessage(string jsonLine, ClientState state, Action<string> log)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(jsonLine);
            JsonElement root = doc.RootElement;
            string type = root.TryGetProperty("type", out var t) ? t.GetString() ?? "" : "";
            switch (type.ToUpperInvariant())
            {
                case "WELCOME":
                    lock (state.Sync)
                    {
                        state.RoomCode = ReadString(root, "roomCode");
                        state.PlayerId = ReadString(root, "playerId");
                        state.SessionToken = ReadString(root, "sessionToken");
                        state.Joined = true;
                    }
                    log($"[TCP] WELCOME room={ReadString(root, "roomCode")} playerId={ReadString(root, "playerId")} token=***");
                    break;
                case "ROSTER":
                    if (root.TryGetProperty("players", out var players))
                        log("[TCP] ROSTER " + string.Join(", ", players.EnumerateArray().Select(p => $"{ReadString(p, "name")}:{ReadInt(p, "score")}")));
                    break;
                case "QUESTION":
                    lock (state.Sync)
                    {
                        state.GameId = ReadString(root, "gameId");
                        state.QuestionId = ReadInt(root, "questionId");
                        state.StartAtMs = ReadLong(root, "startAtMs");
                        state.DeadlineMs = ReadLong(root, "deadlineMs");
                        state.LastSeq = 0;
                        state.LastChoice = "";
                    }
                    log($"[TCP] QUESTION gameId={ReadString(root, "gameId")} qId={ReadInt(root, "questionId")} | {ReadString(root, "text")}");
                    if (root.TryGetProperty("choices", out var choices))
                        foreach (var choice in choices.EnumerateArray()) log("       " + choice.GetString());
                    break;
                case "ACK":
                    log($"[TCP] ACK qId={ReadInt(root, "questionId")} seq={ReadInt(root, "seq")} status={ReadString(root, "status")}");
                    break;
                case "RESULT":
                    log($"[TCP] RESULT qId={ReadInt(root, "questionId")} result={ReadString(root, "result")} points={ReadInt(root, "points")} totalScore={ReadInt(root, "totalScore")} correct={ReadString(root, "correctChoice")}");
                    log($"       {ReadString(root, "explanation")}");
                    break;
                case "ERROR": log($"[TCP] SERVER ERROR: {ReadString(root, "message")}"); break;
                case "PONG": log($"[TCP] PONG serverTimeMs={ReadLong(root, "serverTimeMs")}"); break;
                case "FINISH": log("[TCP] FINISH đã nhận bảng kết quả."); break;
                default: log($"[TCP] {type}: {jsonLine}"); break;
            }
        }
        catch (JsonException) { log("[TCP] Nhận JSON không hợp lệ."); }
    }

    private static string ReadString(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
    private static int ReadInt(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.TryGetInt32(out int n) ? n : 0;
    private static long ReadLong(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.TryGetInt64(out long n) ? n : 0;
    private static string SafeFileName(string name) => string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

    private static void PrintHelp()
    {
        Console.WriteLine("\nLệnh M1:");
        Console.WriteLine("  ping          Gửi PING qua TCP");
        Console.WriteLine("  start         Yêu cầu Server phát câu hỏi (cần ít nhất 2 người)");
        Console.WriteLine("  ans B [seq]   Gửi ANSWER qua UDP; ví dụ: ans B 1");
        Console.WriteLine("  dup           Gửi lại đáp án vừa gửi để kiểm tra duplicate");
        Console.WriteLine("  finish        Yêu cầu Server gửi bảng kết quả");
        Console.WriteLine("  leave / quit  Rời phòng mà không dừng Server\n");
    }
}
