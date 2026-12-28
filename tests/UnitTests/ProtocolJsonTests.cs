using System.Text;
using System.Text.Json;
using QuizSync.Shared.Protocol;

namespace QuizSync.UnitTests;

public class ProtocolJsonTests
{
    // TC08: Kiểm tra quy tắc camelCase.
    [Fact]
    public void Serialize_ShouldUseCamelCase()
    {
        var request = new JoinRoomRequest(
            "Player01",
            "R001"
        );

        string json = ProtocolJson.Serialize(request);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal("JOIN",
            root.GetProperty("type").GetString());

        Assert.Equal("Player01",
            root.GetProperty("name").GetString());

        Assert.Equal("R001",
            root.GetProperty("roomId").GetString());

        Assert.False(root.TryGetProperty("RoomId", out _));
    }

    // TC09: Kiểm tra dữ liệu tiếng Việt qua UTF-8.
    [Fact]
    public void Serialize_ShouldPreserveVietnameseText()
    {
        var request = new CreateRoomRequest(
            "Người chơi thử nghiệm"
        );

        string json = ProtocolJson.Serialize(request);

        byte[] data = Encoding.UTF8.GetBytes(json);

        string receivedJson = Encoding.UTF8.GetString(data);

        using var document = JsonDocument.Parse(receivedJson);

        string? name = document.RootElement
            .GetProperty("name")
            .GetString();

        Assert.Equal("Người chơi thử nghiệm", name);
    }

    // TC10: Bỏ qua null nhưng giữ lại 0 và false.
    [Fact]
    public void Serialize_ShouldIgnoreNullValuesOnly()
    {
        var result = new
        {
            Score = 0,
            Correct = false,
            Explanation = (string?)null,
            Message = ""
        };

        string json = ProtocolJson.Serialize(result);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.False(
            root.TryGetProperty("explanation", out _)
        );

        Assert.Equal(0,
            root.GetProperty("score").GetInt32());

        Assert.False(
            root.GetProperty("correct").GetBoolean()
        );

        Assert.Equal("",
            root.GetProperty("message").GetString());
    }

    // TC11: JSON không chứa ký tự xuống dòng định dạng.
    [Fact]
    public void Serialize_ShouldProduceSingleLineJson()
    {
        var request = new JoinRoomRequest(
            "Player01",
            "R001"
        );

        string json = ProtocolJson.Serialize(request);

        Assert.DoesNotContain("\n", json);
        Assert.DoesNotContain("\r", json);
    }

    // TC18: Kiểm tra chuyển đổi ANSWER hai chiều.
    [Fact]
    public void AnswerDatagram_ShouldRoundTripThroughJson()
    {
        var original = new AnswerDatagram(
            "R001",
            "G001",
            "P001",
            "demo-session",
            5,
            8,
            "B"
        );

        string json = ProtocolJson.Serialize(original);

        var restored = JsonSerializer
            .Deserialize<AnswerDatagram>(
                json,
                ProtocolJson.Options
            );

        Assert.NotNull(restored);
        Assert.Equal(original, restored);
    }
}