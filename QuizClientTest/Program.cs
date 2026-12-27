using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

const string Host = "127.0.0.1";
const int TcpPort = 5000;
const int UdpPort = 5001;
const string RoomId = "ROOM-01";

using var udp = new UdpClient();

// 1. Player 1 tạo phòng
using var tcp1 = new TcpClient(Host, TcpPort);
var s1 = tcp1.GetStream();
await SendFrameAsync(s1, new { type = "CREATE_ROOM", roomId = RoomId, playerId = "bot_01" });
var join1 = JsonDocument.Parse((await ReadFrameAsync(s1))!).RootElement;
var sid1 = join1.GetProperty("sessionId").GetString()!;
var qId1 = join1.GetProperty("question").GetProperty("id").GetString()!;
Console.WriteLine($"[C1] Joined {RoomId} | Q={qId1} | session={Mask(sid1)}");

// 2. Player 2 vào cùng phòng
using var tcp2 = new TcpClient(Host, TcpPort);
var s2 = tcp2.GetStream();
await SendFrameAsync(s2, new { type = "JOIN_ROOM", roomId = RoomId, playerId = "bot_02" });
var join2 = JsonDocument.Parse((await ReadFrameAsync(s2))!).RootElement;
var sid2 = join2.GetProperty("sessionId").GetString()!;
var qId2 = join2.GetProperty("question").GetProperty("id").GetString()!;
Console.WriteLine($"[C2] Joined {RoomId} | Q={qId2} | session={Mask(sid2)}");

// 3. Test gói không hợp lệ (sai questionId)
await SendUdpAsync(udp, new { type = "ANSWER", roomId = RoomId, sessionId = sid1, playerId = "bot_01", questionId = "Q999", seq = 99, answer = "B" });

// 4. Player 1 gửi đáp án đúng seq=1 và gửi TRÙNG lại seq=1
await SendUdpAsync(udp, new { type = "ANSWER", roomId = RoomId, sessionId = sid1, playerId = "bot_01", questionId = qId1, seq = 1, answer = "B" });
await SendUdpAsync(udp, new { type = "ANSWER", roomId = RoomId, sessionId = sid1, playerId = "bot_01", questionId = qId1, seq = 1, answer = "B" });

Console.WriteLine("[C1] " + await ReadFrameAsync(s1)); // ACK
Console.WriteLine("[C1] " + await ReadFrameAsync(s1)); // RESULT

// 5. Player 1 rời phòng trước
tcp1.Close();
Console.WriteLine("[C1] Da ngat ket noi.");
await Task.Delay(300);

// 6. Player 2 vẫn gửi UDP và nhận ACK + RESULT bình thường
await SendUdpAsync(udp, new { type = "ANSWER", roomId = RoomId, sessionId = sid2, playerId = "bot_02", questionId = qId2, seq = 1, answer = "A" });
Console.WriteLine("[C2] " + await ReadFrameAsync(s2)); // ACK
Console.WriteLine("[C2] " + await ReadFrameAsync(s2)); // RESULT

static async Task SendUdpAsync(UdpClient udp, object obj)
{
    var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(obj));
    await udp.SendAsync(bytes, bytes.Length, Host, UdpPort);
}

static async Task SendFrameAsync(NetworkStream stream, object obj)
{
    var payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(obj));
    var header = new byte[4];
    BinaryPrimitives.WriteInt32BigEndian(header, payload.Length);
    await stream.WriteAsync(header);
    await stream.WriteAsync(payload);
}

static async Task<string?> ReadFrameAsync(NetworkStream stream)
{
    var lenBuf = new byte[4];
    if (!await ReadExactAsync(stream, lenBuf)) return null;
    int len = BinaryPrimitives.ReadInt32BigEndian(lenBuf);
    var body = new byte[len];
    if (!await ReadExactAsync(stream, body)) return null;
    return Encoding.UTF8.GetString(body);
}

static async Task<bool> ReadExactAsync(NetworkStream stream, byte[] buffer)
{
    int offset = 0;
    while (offset < buffer.Length)
    {
        int n = await stream.ReadAsync(buffer.AsMemory(offset, buffer.Length - offset));
        if (n == 0) return false;
        offset += n;
    }
    return true;
}

static string Mask(string s) => string.IsNullOrEmpty(s) ? "***" : "***" + s[^Math.Min(4, s.Length)..];
