using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace QuizSync.Shared.Protocol;

public sealed record PlayerInfo(string PlayerId, string Name);

public sealed record RankingEntry(int? Rank, string PlayerId, string Name, int? Score);

/// <summary>
/// Bản tin TCP do server gửi về (WELCOME, ROSTER, PONG, QUESTION, ACK, RESULT, FINISH, ERROR).
/// Chỉ đọc các trường cần cho client; trường lạ được bỏ qua. Có vài tên trường thay thế
/// (ví dụ explanation/comment) để dễ ghép với server của TV2.
/// </summary>
public sealed class ServerMessage
{
    public string Type { get; init; } = "";
    public string? RoomId { get; init; }
    public string? PlayerId { get; init; }
    public string? SessionId { get; init; }
    public string? GameId { get; init; }
    public int? QuestionId { get; init; }
    public string? Text { get; init; }
    public IReadOnlyDictionary<string, string>? Options { get; init; }
    public long? StartAtMs { get; init; }
    public long? DeadlineMs { get; init; }
    public long? ClientTimeMs { get; init; }
    public long? ServerTimeMs { get; init; }
    public int? Seq { get; init; }
    public string? Status { get; init; }
    public string? Reason { get; init; }
    public string? CorrectChoice { get; init; }
    public string? YourChoice { get; init; }
    public bool? Correct { get; init; }
    public int? Score { get; init; }
    public int? RoundScore { get; init; }
    public string? Explanation { get; init; }
    public string? Message { get; init; }
    public IReadOnlyList<PlayerInfo> Players { get; init; } = Array.Empty<PlayerInfo>();
    public IReadOnlyList<RankingEntry> Ranking { get; init; } = Array.Empty<RankingEntry>();

    public static ServerMessage? TryParse(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;

            string? type = GetString(root, "type");
            if (string.IsNullOrWhiteSpace(type)) return null;
            string normalizedType = type.Trim().ToUpperInvariant();

            return new ServerMessage
            {
                Type = normalizedType,
                RoomId = GetString(root, "roomId"),
                PlayerId = GetString(root, "playerId"),
                SessionId = GetString(root, "sessionId"),
                GameId = GetString(root, "gameId"),
                QuestionId = GetInt(root, "questionId"),
                Text = GetString(root, "text", "questionText"),
                Options = ParseOptions(root),
                StartAtMs = GetLong(root, "startAtMs", "startAt"),
                DeadlineMs = GetLong(root, "deadlineMs", "deadline"),
                ClientTimeMs = GetLong(root, "clientTimeMs"),
                ServerTimeMs = GetLong(root, "serverTimeMs", "serverTime"),
                Seq = GetInt(root, "seq"),
                Status = GetString(root, "status")?.ToLowerInvariant(),
                Reason = GetString(root, "reason", "detail"),
                CorrectChoice = GetString(root, "correctChoice", "correctAnswer", "answer"),
                YourChoice = GetString(root, "yourChoice", "selectedChoice"),
                Correct = GetBool(root, "correct", "isCorrect"),
                Score = GetInt(root, "score", "totalScore"),
                RoundScore = GetInt(root, "roundScore", "earned", "points"),
                Explanation = GetString(root, "explanation", "comment", "feedback"),
                Message = GetString(root, "message", "error"),
                Players = ParsePlayers(root),
                Ranking = ParseRanking(root, normalizedType),
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryGetProperty(JsonElement element, out JsonElement value, params string[] names)
    {
        foreach (var property in element.EnumerateObject())
        {
            foreach (string name in names)
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
        }
        value = default;
        return false;
    }

    private static string? GetString(JsonElement element, params string[] names)
    {
        if (!TryGetProperty(element, out var value, names)) return null;
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => null,
        };
    }

    private static long? GetLong(JsonElement element, params string[] names)
    {
        if (!TryGetProperty(element, out var value, names)) return null;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long number)) return number;
        if (value.ValueKind == JsonValueKind.String &&
            long.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number)) return number;
        return null;
    }

    private static int? GetInt(JsonElement element, params string[] names)
    {
        if (!TryGetProperty(element, out var value, names)) return null;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number)) return number;
        if (value.ValueKind == JsonValueKind.String &&
            int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number)) return number;
        return null;
    }

    private static bool? GetBool(JsonElement element, params string[] names)
    {
        if (!TryGetProperty(element, out var value, names)) return null;
        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String => bool.TryParse(value.GetString(), out bool parsed) ? parsed : null,
            _ => null,
        };
    }

    private static IReadOnlyDictionary<string, string>? ParseOptions(JsonElement root)
    {
        if (!TryGetProperty(root, out var options, "options")) return null;

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (options.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in options.EnumerateObject())
            {
                string? text = property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString(),
                    JsonValueKind.Number => property.Value.GetRawText(),
                    _ => null,
                };
                if (text is not null) result[property.Name.Trim().ToUpperInvariant()] = text;
            }
        }
        else if (options.ValueKind == JsonValueKind.Array)
        {
            int index = 0;
            foreach (var item in options.EnumerateArray())
            {
                string key = ((char)('A' + index)).ToString();
                string? text = null;
                if (item.ValueKind == JsonValueKind.String)
                {
                    text = item.GetString();
                }
                else if (item.ValueKind == JsonValueKind.Object)
                {
                    key = (GetString(item, "key", "choice", "id") ?? key).Trim().ToUpperInvariant();
                    text = GetString(item, "text", "value", "content");
                }
                if (text is not null) result[key] = text;
                index++;
            }
        }
        return result.Count > 0 ? result : null;
    }

    private static IReadOnlyList<PlayerInfo> ParsePlayers(JsonElement root)
    {
        if (!TryGetProperty(root, out var players, "players", "roster") || players.ValueKind != JsonValueKind.Array)
            return Array.Empty<PlayerInfo>();

        var result = new List<PlayerInfo>();
        foreach (var item in players.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                string? name = item.GetString();
                if (!string.IsNullOrWhiteSpace(name)) result.Add(new PlayerInfo("", name));
            }
            else if (item.ValueKind == JsonValueKind.Object)
            {
                string id = GetString(item, "playerId", "id") ?? "";
                string name = GetString(item, "name", "playerName") ?? id;
                if (id.Length > 0 || name.Length > 0) result.Add(new PlayerInfo(id, name));
            }
        }
        return result;
    }

    private static IReadOnlyList<RankingEntry> ParseRanking(JsonElement root, string type)
    {
        JsonElement array;
        bool found = TryGetProperty(root, out array, "ranking", "leaderboard", "standings");
        if (!found && type == MessageTypes.Finish)
        {
            found = TryGetProperty(root, out array, "players");
        }
        if (!found || array.ValueKind != JsonValueKind.Array) return Array.Empty<RankingEntry>();

        var result = new List<RankingEntry>();
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                string? name = item.GetString();
                if (!string.IsNullOrWhiteSpace(name)) result.Add(new RankingEntry(null, "", name, null));
            }
            else if (item.ValueKind == JsonValueKind.Object)
            {
                int? rank = GetInt(item, "rank", "position", "place");
                string id = GetString(item, "playerId", "id") ?? "";
                string name = GetString(item, "name", "playerName") ?? id;
                int? score = GetInt(item, "score", "totalScore", "points");
                if (id.Length > 0 || name.Length > 0) result.Add(new RankingEntry(rank, id, name, score));
            }
        }
        return result;
    }
}
