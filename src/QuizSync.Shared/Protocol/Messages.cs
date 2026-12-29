using System.Text.Json.Serialization;

namespace QuizSync.Shared.Protocol;

/// <summary>
/// TCP: Yêu cầu tạo phòng mới.
/// </summary>
[method: JsonConstructor]
public sealed record CreateRoomRequest(
    string Type,
    string Name)
{
    public CreateRoomRequest(string name)
        : this(MessageTypes.Create, name) { }
}

/// <summary>
/// TCP: Yêu cầu tham gia phòng đã có.
/// </summary>
[method: JsonConstructor]
public sealed record JoinRoomRequest(
    string Type,
    string Name,
    string RoomId)
{
    public JoinRoomRequest(string name, string roomId)
        : this(MessageTypes.Join, name, roomId) { }
}

/// <summary>
/// TCP: Rời phòng và kết thúc phiên.
/// </summary>
[method: JsonConstructor]
public sealed record LeaveRequest(string Type)
{
    public LeaveRequest()
        : this(MessageTypes.Leave) { }
}

/// <summary>
/// TCP: Đo chênh lệch đồng hồ với Server.
/// </summary>
[method: JsonConstructor]
public sealed record PingRequest(
    string Type,
    long ClientTimeMs)
{
    public PingRequest(long clientTimeMs)
        : this(MessageTypes.Ping, clientTimeMs) { }
}

/// <summary>
/// UDP: Một lượt trả lời.
/// Gửi lại cùng lượt phải giữ nguyên Seq.
/// </summary>
[method: JsonConstructor]
public sealed record AnswerDatagram(
    string Type,
    string RoomId,
    string GameId,
    string PlayerId,
    string SessionId,
    int QuestionId,
    int Seq,
    string Choice)
{
    public AnswerDatagram(
        string roomId,
        string gameId,
        string playerId,
        string sessionId,
        int questionId,
        int seq,
        string choice)
        : this(
            MessageTypes.Answer,
            roomId,
            gameId,
            playerId,
            sessionId,
            questionId,
            seq,
            choice)
    {
    }
}