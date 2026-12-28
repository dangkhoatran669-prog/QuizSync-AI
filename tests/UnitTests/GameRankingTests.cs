using QuizSync.Game;

namespace QuizSync.UnitTests;

public class GameRankingTests
{
    // TC36: Sắp xếp điểm từ cao xuống thấp.
    [Fact]
    public void Ranking_ShouldSortByScoreDescending()
    {
        var scores = new Dictionary<string, int>
        {
            { "P001", 5 },
            { "P002", 10 },
            { "P003", 8 }
        };

        var ranking = GameRanking.Calculate(scores);

        Assert.Equal(3, ranking.Count);

        Assert.Equal("P002", ranking[0].PlayerId);
        Assert.Equal(10, ranking[0].Score);
        Assert.Equal(1, ranking[0].Rank);

        Assert.Equal("P003", ranking[1].PlayerId);
        Assert.Equal(8, ranking[1].Score);
        Assert.Equal(2, ranking[1].Rank);

        Assert.Equal("P001", ranking[2].PlayerId);
        Assert.Equal(5, ranking[2].Score);
        Assert.Equal(3, ranking[2].Rank);
    }

    // TC37: Người chơi bằng điểm phải cùng hạng.
    [Fact]
    public void EqualScores_ShouldHaveSameRank()
    {
        var scores = new Dictionary<string, int>
        {
            { "P001", 10 },
            { "P002", 8 },
            { "P003", 8 },
            { "P004", 5 }
        };

        var ranking = GameRanking.Calculate(scores);

        Assert.Equal(4, ranking.Count);

        Assert.Equal(1, ranking[0].Rank);
        Assert.Equal(2, ranking[1].Rank);
        Assert.Equal(2, ranking[2].Rank);
        Assert.Equal(4, ranking[3].Rank);

        Assert.Equal(ranking[1].Score, ranking[2].Score);
    }

    // TC38: Không có người chơi.
    [Fact]
    public void EmptyScores_ShouldReturnEmptyRanking()
    {
        var scores = new Dictionary<string, int>();

        var ranking = GameRanking.Calculate(scores);

        Assert.NotNull(ranking);
        Assert.Empty(ranking);
    }
}