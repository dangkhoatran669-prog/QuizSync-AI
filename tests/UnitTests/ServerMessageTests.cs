using QuizSync.Shared.Protocol;

namespace QuizSync.UnitTests;

public class ServerMessageTests
{
    // TC12: Phân tích bản tin ACK hợp lệ.
    [Fact]
    public void TryParse_ValidAck_ShouldReturnMessage()
    {
        string json =
            """
            {"type":"ACK","questionId":5,"seq":8,"status":"accepted"}
            """;

        var message = ServerMessage.TryParse(json);

        Assert.NotNull(message);
        Assert.Equal("ACK", message.Type);
        Assert.Equal(5, message.QuestionId);
        Assert.Equal(8, message.Seq);
        Assert.Equal("accepted", message.Status);
        Assert.Null(message.Score);
    }

    // TC13: JSON sai cú pháp.
    [Fact]
    public void TryParse_InvalidJson_ShouldReturnNull()
    {
        string json = "{\"type\":\"ACK\"";

        var message = ServerMessage.TryParse(json);

        Assert.Null(message);
    }

    // TC14: JSON thiếu trường type.
    [Fact]
    public void TryParse_MissingType_ShouldReturnNull()
    {
        string json =
            """
            {"score":10}
            """;

        var message = ServerMessage.TryParse(json);

        Assert.Null(message);
    }

    // TC15: Chuỗi rỗng hoặc chỉ có khoảng trắng.
    [Fact]
    public void TryParse_EmptyInput_ShouldReturnNull()
    {
        Assert.Null(ServerMessage.TryParse(""));
        Assert.Null(ServerMessage.TryParse("   "));
        Assert.Null(ServerMessage.TryParse("\n"));
    }

    // TC16: Phần tử gốc là Array thay vì Object.
    [Fact]
    public void TryParse_ArrayRoot_ShouldReturnNull()
    {
        string json =
            """
            [{"type":"ACK"}]
            """;

        var message = ServerMessage.TryParse(json);

        Assert.Null(message);
    }

    // TC17: Chuẩn hóa Type, đọc tên trường thay thế.
    [Fact]
    public void TryParse_ShouldNormalizeTypeAndReadAliases()
    {
        string json =
            """
            {
                "type": "  result  ",
                "totalScore": 15,
                "correctAnswer": "C",
                "questionId": 8
            }
            """;

        var message = ServerMessage.TryParse(json);

        Assert.NotNull(message);
        Assert.Equal("RESULT", message.Type);
        Assert.Equal(15, message.Score);
        Assert.Equal("C", message.CorrectChoice);
        Assert.Equal(8, message.QuestionId);
        Assert.Null(message.Status);
    }
}