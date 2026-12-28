using QuizSync.Shared.Protocol;

namespace QuizSync.UnitTests;

public class MessagesTests
{
    // TC05: Kiểm tra yêu cầu tạo phòng.
    [Fact]
    public void CreateRoomRequest_ShouldSetCorrectValues()
    {
        var request = new CreateRoomRequest("Player01");

        Assert.Equal("CREATE", request.Type);
        Assert.Equal("Player01", request.Name);
    }

    // TC06: Kiểm tra yêu cầu tham gia phòng.
    [Fact]
    public void JoinRoomRequest_ShouldSetCorrectValues()
    {
        var request = new JoinRoomRequest(
            "Player02",
            "R001"
        );

        Assert.Equal("JOIN", request.Type);
        Assert.Equal("Player02", request.Name);
        Assert.Equal("R001", request.RoomId);
    }

    // TC07: Kiểm tra đầy đủ thông tin bản tin ANSWER.
    [Fact]
    public void AnswerDatagram_ShouldSetAllFields()
    {
        var answer = new AnswerDatagram(
            "R001",
            "G001",
            "P001",
            "demo-session",
            5,
            8,
            "B"
        );

        Assert.Equal("ANSWER", answer.Type);
        Assert.Equal("R001", answer.RoomId);
        Assert.Equal("G001", answer.GameId);
        Assert.Equal("P001", answer.PlayerId);
        Assert.Equal("demo-session", answer.SessionId);
        Assert.Equal(5, answer.QuestionId);
        Assert.Equal(8, answer.Seq);
        Assert.Equal("B", answer.Choice);
    }
}