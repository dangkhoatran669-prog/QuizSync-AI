namespace QuizSync.Shared.Protocol;

/// <summary>TCP: xin tạo phòng mới và gửi tên người chơi.</summary>
public sealed record CreateRoomRequest(string Type, string Name)
{
    public CreateRoomRequest(string name) : this(MessageTypes.Create, name) { }
}

/// <summary>TCP: xin vào phòng đã có bằng mã phòng.</summary>
public sealed record JoinRoomRequest(string Type, string Name, string RoomId)
{
    public JoinRoomRequest(string name, string roomId) : this(MessageTypes.Join, name, roomId) { }
}

/// <summary>TCP: rời phòng, kết thúc phiên.</summary>
public sealed record LeaveRequest(string Type)
{
    public LeaveRequest() : this(MessageTypes.Leave) { }
}

/// <summary>TCP: mẫu đo chênh lệch đồng hồ với server.</summary>
public sealed record PingRequest(string Type, long ClientTimeMs)
{
    public PingRequest(long clientTimeMs) : this(MessageTypes.Ping, clientTimeMs) { }
}

/// <summary>UDP: một lượt trả lời. Gửi lại cùng lượt thì giữ nguyên seq.</summary>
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
    public AnswerDatagram(string roomId, string gameId, string playerId, string sessionId, int questionId, int seq, string choice)
        : this(MessageTypes.Answer, roomId, gameId, playerId, sessionId, questionId, seq, choice) { }
}
