namespace QuizSync.Game;

/// <summary>
/// Thông tin thứ hạng của một người chơi.
/// </summary>
public sealed record GameRank(
    int Rank,
    string PlayerId,
    int Score
);

/// <summary>
/// Xếp hạng theo điểm giảm dần.
/// Người bằng điểm có cùng thứ hạng.
/// </summary>
public static class GameRanking
{
    public static IReadOnlyList<GameRank> Calculate(
        IReadOnlyDictionary<string, int> scores)
    {
        ArgumentNullException.ThrowIfNull(scores);

        // Sắp xếp điểm từ cao xuống thấp.
        // Nếu bằng điểm, sắp xếp theo PlayerId
        // để thứ tự hiển thị ổn định.
        var sortedPlayers = scores
            .OrderByDescending(player => player.Value)
            .ThenBy(player => player.Key, StringComparer.Ordinal)
            .ToList();

        var ranking = new List<GameRank>();

        int currentRank = 0;
        int? previousScore = null;

        for (int i = 0; i < sortedPlayers.Count; i++)
        {
            var player = sortedPlayers[i];

            // Chỉ thay đổi thứ hạng khi điểm khác nhau.
            if (previousScore != player.Value)
            {
                currentRank = i + 1;
            }

            ranking.Add(new GameRank(
                currentRank,
                player.Key,
                player.Value
            ));

            previousScore = player.Value;
        }

        return ranking.AsReadOnly();
    }
}