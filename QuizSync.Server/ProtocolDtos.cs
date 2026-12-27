using System.Text.Json.Serialization;

namespace QuizSync.Server;

public sealed record SampleQuestion(
    int QuestionId,
    string Text,
    string[] Choices,
    string CorrectChoice,
    string Explanation);

public sealed class UdpAnswerPacket
{
    [JsonPropertyName("type")] public string Type { get; set; } = "ANSWER";
    [JsonPropertyName("roomCode")] public string RoomCode { get; set; } = "";
    [JsonPropertyName("gameId")] public string GameId { get; set; } = "";
    [JsonPropertyName("sessionToken")] public string SessionToken { get; set; } = "";
    [JsonPropertyName("questionId")] public int QuestionId { get; set; }
    [JsonPropertyName("choice")] public string Choice { get; set; } = "";
    [JsonPropertyName("seq")] public int Seq { get; set; }
}

public sealed record WelcomeMsg(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("roomCode")] string RoomCode,
    [property: JsonPropertyName("playerId")] string PlayerId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("sessionToken")] string SessionToken);

public sealed record RosterPlayer(
    [property: JsonPropertyName("playerId")] string PlayerId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("score")] int Score);

public sealed record RosterMsg(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("roomCode")] string RoomCode,
    [property: JsonPropertyName("players")] List<RosterPlayer> Players);

public sealed record PongMsg(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("clientTimeMs")] long ClientTimeMs,
    [property: JsonPropertyName("serverTimeMs")] long ServerTimeMs);

public sealed record QuestionMsg(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("gameId")] string GameId,
    [property: JsonPropertyName("questionId")] int QuestionId,
    [property: JsonPropertyName("text")] string Text,
    [property: JsonPropertyName("choices")] string[] Choices,
    [property: JsonPropertyName("startAtMs")] long StartAtMs,
    [property: JsonPropertyName("deadlineMs")] long DeadlineMs);

public sealed record AckMsg(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("gameId")] string GameId,
    [property: JsonPropertyName("questionId")] int QuestionId,
    [property: JsonPropertyName("seq")] int Seq,
    [property: JsonPropertyName("status")] string Status);

public sealed record ResultMsg(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("gameId")] string GameId,
    [property: JsonPropertyName("questionId")] int QuestionId,
    [property: JsonPropertyName("result")] string Result,
    [property: JsonPropertyName("points")] int Points,
    [property: JsonPropertyName("totalScore")] int TotalScore,
    [property: JsonPropertyName("correctChoice")] string CorrectChoice,
    [property: JsonPropertyName("explanation")] string Explanation);

public sealed record FinishMsg(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("gameId")] string GameId,
    [property: JsonPropertyName("leaderboard")] List<RosterPlayer> Leaderboard);
