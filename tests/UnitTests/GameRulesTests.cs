using QuizSync.Game;
using QuizSync.Shared.Protocol;

namespace QuizSync.UnitTests;

public class GameRulesTests
{
    // Tạo môi trường chơi thử.
    // Trận G001, hai người chơi, đáp án đúng là B.
    // Thời gian trả lời từ 1000 đến trước 11000 ms.
    private static GameRules CreateGame()
    {
        var game = new GameRules("G001");

        game.RegisterPlayer("P001");
        game.RegisterPlayer("P002");

        game.StartQuestion(
            questionId: 1,
            correctChoice: "B",
            startAtMs: 1000,
            deadlineMs: 11000
        );

        return game;
    }

    // Tạo bản tin UDP ANSWER mô phỏng.
    private static AnswerDatagram CreateAnswer(
        string playerId = "P001",
        string choice = "B",
        int seq = 1,
        int questionId = 1,
        string gameId = "G001")
    {
        return new AnswerDatagram(
            "R001",
            gameId,
            playerId,
            "demo-session",
            questionId,
            seq,
            choice
        );
    }

    // TC19: Trả lời đúng cộng 1 điểm.
    [Fact]
    public void CorrectAnswer_ShouldAddOnePoint()
    {
        var game = CreateGame();

        var status = game.SubmitAnswer(
            CreateAnswer(choice: "B"), 5000);

        Assert.Equal("accepted", status);

        var results = game.CloseQuestion(11000);

        var result = results.Single(
            p => p.PlayerId == "P001");

        Assert.True(result.Correct);
        Assert.Equal(1, result.RoundScore);
        Assert.Equal(1, game.GetScore("P001"));
    }

    // TC20: Trả lời sai nhận 0 điểm.
    [Fact]
    public void WrongAnswer_ShouldGiveZeroPoints()
    {
        var game = CreateGame();

        var status = game.SubmitAnswer(
            CreateAnswer(choice: "A"), 5000);

        Assert.Equal("accepted", status);

        var results = game.CloseQuestion(11000);

        var result = results.Single(
            p => p.PlayerId == "P001");

        Assert.False(result.Correct);
        Assert.Equal(0, result.RoundScore);
        Assert.Equal(0, game.GetScore("P001"));
    }

    // TC21: Không trả lời nhận 0 điểm.
    [Fact]
    public void NoAnswer_ShouldGiveZeroPoints()
    {
        var game = CreateGame();

        var results = game.CloseQuestion(11000);

        var result = results.Single(
            p => p.PlayerId == "P001");

        Assert.Null(result.YourChoice);
        Assert.False(result.Correct);
        Assert.Equal(0, result.TotalScore);
    }

    // TC22: Gửi lại cùng Seq không cộng thêm điểm.
    [Fact]
    public void SameSeq_ShouldReturnDuplicate()
    {
        var game = CreateGame();

        var answer = CreateAnswer(seq: 1);

        var first = game.SubmitAnswer(answer, 5000);
        var second = game.SubmitAnswer(answer, 5250);

        Assert.Equal("accepted", first);
        Assert.Equal("duplicate", second);

        game.CloseQuestion(11000);

        Assert.Equal(1, game.GetScore("P001"));
    }

    // TC23: Đổi Seq vẫn không được chấm lại.
    [Fact]
    public void DifferentSeq_ShouldReturnDuplicate()
    {
        var game = CreateGame();

        var first = game.SubmitAnswer(
            CreateAnswer(seq: 1), 5000);

        var second = game.SubmitAnswer(
            CreateAnswer(seq: 2), 5500);

        Assert.Equal("accepted", first);
        Assert.Equal("duplicate", second);

        game.CloseQuestion(11000);

        Assert.Equal(1, game.GetScore("P001"));
    }

    // TC24: Chỉ ghi nhận đáp án hợp lệ đầu tiên.
    [Fact]
    public void ChangedChoice_ShouldKeepFirstAnswer()
    {
        var game = CreateGame();

        var first = game.SubmitAnswer(
            CreateAnswer(choice: "A", seq: 1), 3000);

        var second = game.SubmitAnswer(
            CreateAnswer(choice: "B", seq: 2), 4000);

        Assert.Equal("accepted", first);
        Assert.Equal("duplicate", second);

        var results = game.CloseQuestion(11000);

        var result = results.Single(
            p => p.PlayerId == "P001");

        Assert.Equal("A", result.YourChoice);
        Assert.Equal(0, result.TotalScore);
    }

    // TC25: Trả lời trước thời gian bắt đầu.
    [Fact]
    public void BeforeStart_ShouldReturnLate()
    {
        var game = CreateGame();

        var status = game.SubmitAnswer(
            CreateAnswer(), 999);

        Assert.Equal("late", status);
    }

    // TC26: Trả lời đúng thời điểm bắt đầu.
    [Fact]
    public void AtStartTime_ShouldBeAccepted()
    {
        var game = CreateGame();

        var status = game.SubmitAnswer(
            CreateAnswer(), 1000);

        Assert.Equal("accepted", status);
    }

    // TC27: Trả lời trước hạn 1 mili giây.
    [Fact]
    public void JustBeforeDeadline_ShouldBeAccepted()
    {
        var game = CreateGame();

        var status = game.SubmitAnswer(
            CreateAnswer(), 10999);

        Assert.Equal("accepted", status);
    }

    // TC28: Trả lời đúng thời điểm hết hạn.
    [Fact]
    public void AtDeadline_ShouldReturnLate()
    {
        var game = CreateGame();

        var status = game.SubmitAnswer(
            CreateAnswer(), 11000);

        Assert.Equal("late", status);
    }

    // TC29: Đáp án ngoài A-D.
    [Fact]
    public void InvalidChoice_ShouldReturnInvalid()
    {
        var game = CreateGame();

        var status = game.SubmitAnswer(
            CreateAnswer(choice: "E"), 5000);

        Assert.Equal("invalid", status);

        // Lựa chọn sai định dạng không làm mất lượt.
        var valid = game.SubmitAnswer(
            CreateAnswer(choice: "B", seq: 2), 5500);

        Assert.Equal("accepted", valid);
    }

    // TC30: Sai mã trận đấu.
    [Fact]
    public void WrongGameId_ShouldReturnInvalid()
    {
        var game = CreateGame();

        var status = game.SubmitAnswer(
            CreateAnswer(gameId: "G999"), 5000);

        Assert.Equal("invalid", status);
    }

    // TC31: Người chơi chưa đăng ký.
    [Fact]
    public void UnknownPlayer_ShouldReturnInvalid()
    {
        var game = CreateGame();

        var status = game.SubmitAnswer(
            CreateAnswer(playerId: "P999"), 5000);

        Assert.Equal("invalid", status);
    }

    // TC32: Sai mã câu hỏi.
    [Fact]
    public void WrongQuestionId_ShouldReturnInvalid()
    {
        var game = CreateGame();

        var status = game.SubmitAnswer(
            CreateAnswer(questionId: 99), 5000);

        Assert.Equal("invalid", status);
    }

    // TC33: Hai người chơi có kết quả độc lập.
    [Fact]
    public void TwoPlayers_ShouldHaveIndependentScores()
    {
        var game = CreateGame();

        var first = game.SubmitAnswer(
            CreateAnswer(
                playerId: "P001",
                choice: "B"),
            3000);

        var second = game.SubmitAnswer(
            CreateAnswer(
                playerId: "P002",
                choice: "A"),
            4000);

        Assert.Equal("accepted", first);
        Assert.Equal("accepted", second);

        game.CloseQuestion(11000);

        Assert.Equal(1, game.GetScore("P001"));
        Assert.Equal(0, game.GetScore("P002"));
    }

    // TC34: Không công bố kết quả trước thời hạn.
    [Fact]
    public void CloseBeforeDeadline_ShouldThrowException()
    {
        var game = CreateGame();

        game.SubmitAnswer(CreateAnswer(), 3000);

        Assert.Throws<InvalidOperationException>(
            () => game.CloseQuestion(5000)
        );

        Assert.Equal(0, game.GetScore("P001"));

        game.CloseQuestion(11000);

        Assert.Equal(1, game.GetScore("P001"));
    }

    // TC35: 50 lượt gửi song song từ cùng người chơi.
    [Fact]
    public async Task ConcurrentAnswers_ShouldAcceptOnlyOnce()
    {
        var game = CreateGame();

        var tasks = Enumerable.Range(1, 50)
            .Select(seq => Task.Run(() =>
                game.SubmitAnswer(
                    CreateAnswer(seq: seq),
                    5000
                )
            ))
            .ToArray();

        string[] statuses = await Task.WhenAll(tasks);

        Assert.Equal(
            1,
            statuses.Count(s => s == "accepted")
        );

        Assert.Equal(
            49,
            statuses.Count(s => s == "duplicate")
        );

        game.CloseQuestion(11000);

        Assert.Equal(1, game.GetScore("P001"));
    }
}