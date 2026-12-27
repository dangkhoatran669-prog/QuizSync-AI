namespace QuizSync.Server;

/// <summary>Chịu trách nhiệm chấm điểm; Server gọi lớp này sau khi xác thực ANSWER.</summary>
public sealed class Game
{
    public ResultMsg Grade(SampleQuestion question, string choice, int currentScore, string gameId)
    {
        bool correct = string.Equals(
            choice.Trim(), question.CorrectChoice,
            StringComparison.OrdinalIgnoreCase);

        int points = correct ? 1 : 0;
        return new ResultMsg(
            Type: "RESULT",
            GameId: gameId,
            QuestionId: question.QuestionId,
            Result: correct ? "CORRECT" : "WRONG",
            Points: points,
            TotalScore: currentScore + points,
            CorrectChoice: question.CorrectChoice,
            Explanation: question.Explanation);
    }
}
