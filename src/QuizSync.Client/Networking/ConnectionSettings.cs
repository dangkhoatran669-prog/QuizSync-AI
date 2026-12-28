using QuizSync.Shared.Protocol;

namespace QuizSync.Client.Networking;

/// <summary>Thông tin người chơi nhập ở màn hình kết nối.</summary>
public sealed record ConnectionSettings(string Host, int TcpPort, int UdpPort, string PlayerName, string? RoomCode)
{
    public static ConnectionSettings Default { get; } =
        new("127.0.0.1", ProtocolConstants.DefaultTcpPort, ProtocolConstants.DefaultUdpPort, "", null);
}
