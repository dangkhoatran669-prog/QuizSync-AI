namespace QuizSync.Shared.Protocol;

/// <summary>Giá trị mặc định và giới hạn theo docs/protocol.md v0.1.</summary>
public static class ProtocolConstants
{
    public const int DefaultTcpPort = 9121;
    public const int DefaultUdpPort = 9122;

    // Gửi lại cùng seq tối đa 2 lần, cách nhau 250 ms, khi còn trong hạn câu hỏi.
    public const int MaxAnswerRetries = 2;
    public const int RetryDelayMs = 250;

    public const string StatusAccepted = "accepted";
    public const string StatusDuplicate = "duplicate";
    public const string StatusLate = "late";
    public const string StatusInvalid = "invalid";
}

/// <summary>Loại bản tin JSON (không phân biệt chữ hoa, thường khi nhận).</summary>
public static class MessageTypes
{
    public const string Create = "CREATE";
    public const string Join = "JOIN";
    public const string Leave = "LEAVE";
    public const string Ping = "PING";
    public const string Pong = "PONG";
    public const string Welcome = "WELCOME";
    public const string Roster = "ROSTER";
    public const string Question = "QUESTION";
    public const string Answer = "ANSWER";
    public const string Ack = "ACK";
    public const string Result = "RESULT";
    public const string Finish = "FINISH";
    public const string Error = "ERROR";
}
