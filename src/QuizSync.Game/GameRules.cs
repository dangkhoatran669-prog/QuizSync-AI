using QuizSync.Shared.Protocol;

namespace QuizSync.Game;

/// <summary>
/// Kết quả của người chơi sau khi khóa câu hỏi.
/// </summary>
public sealed record PlayerResult(
    string GameId,
    string PlayerId,
    int QuestionId,
    string? YourChoice,
    string CorrectChoice,
    bool Correct,
    int RoundScore,
    int TotalScore
);

/// <summary>
/// Quản lý luật chơi của một trận đấu.
/// Mỗi trận sử dụng một đối tượng GameRules riêng.
/// </summary>
public sealed class GameRules
{
    // Đồng bộ khi nhiều Client trả lời cùng lúc.
    private readonly object _syncRoot = new();

    // Lưu tổng điểm từng người chơi.
    private readonly Dictionary<string, int> _scores = new();

    // Lưu lựa chọn đầu tiên theo trận, người và câu.
    private readonly Dictionary<
        (string GameId, string PlayerId, int QuestionId),
        string> _answers = new();

    // Lưu các câu hỏi đã sử dụng trong trận.
    private readonly HashSet<int> _usedQuestions = new();

    private int _questionId;
    private string _correctChoice = "";
    private long _startAtMs;
    private long _deadlineMs;
    private bool _questionOpen;

    public string GameId { get; }

    // 1. Khởi tạo trận đấu.
    public GameRules(string gameId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameId);

        GameId = gameId;
    }

    // 2. Đăng ký người chơi.
    public bool RegisterPlayer(string playerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(playerId);

        lock (_syncRoot)
        {
            return _scores.TryAdd(playerId, 0);
        }
    }

    // 3. Thiết lập câu hỏi mới.
    public void StartQuestion(
        int questionId,
        string correctChoice,
        long startAtMs,
        long deadlineMs)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(correctChoice);

        string normalizedChoice =
            correctChoice.Trim().ToUpperInvariant();

        if (questionId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(questionId));
        }

        if (normalizedChoice is not ("A" or "B" or "C" or "D"))
        {
            throw new ArgumentException(
                "Đáp án đúng phải thuộc A-D.",
                nameof(correctChoice));
        }

        if (deadlineMs <= startAtMs)
        {
            throw new ArgumentException(
                "Thời gian kết thúc phải lớn hơn thời gian bắt đầu.");
        }

        lock (_syncRoot)
        {
            if (_questionOpen)
            {
                throw new InvalidOperationException(
                    "Câu hỏi trước chưa được khóa.");
            }

            if (!_usedQuestions.Add(questionId))
            {
                throw new InvalidOperationException(
                    "Câu hỏi đã được sử dụng trong trận.");
            }

            _questionId = questionId;
            _correctChoice = normalizedChoice;
            _startAtMs = startAtMs;
            _deadlineMs = deadlineMs;
            _questionOpen = true;
        }
    }

    // 4. Tiếp nhận đáp án sau khi Server xác thực phiên.
    public string SubmitAnswer(
        AnswerDatagram answer,
        long receivedAtMs)
    {
        ArgumentNullException.ThrowIfNull(answer);

        lock (_syncRoot)
        {
            // Kiểm tra loại bản tin, trận, câu và người chơi.
            if (!string.Equals(
                    answer.Type,
                    MessageTypes.Answer,
                    StringComparison.OrdinalIgnoreCase)
                || answer.GameId != GameId
                || answer.QuestionId != _questionId
                || string.IsNullOrWhiteSpace(answer.PlayerId)
                || !_scores.ContainsKey(answer.PlayerId))
            {
                return ProtocolConstants.StatusInvalid;
            }

            // Kiểm tra thời gian nhận tại Server.
            if (!_questionOpen
                || receivedAtMs < _startAtMs
                || receivedAtMs >= _deadlineMs)
            {
                return ProtocolConstants.StatusLate;
            }

            // Kiểm tra Seq và đáp án.
            if (answer.Seq <= 0
                || string.IsNullOrWhiteSpace(answer.Choice))
            {
                return ProtocolConstants.StatusInvalid;
            }

            string choice =
                answer.Choice.Trim().ToUpperInvariant();

            if (choice is not ("A" or "B" or "C" or "D"))
            {
                return ProtocolConstants.StatusInvalid;
            }

            // Khóa duy nhất chống chấm điểm trùng.
            var key = (
                GameId,
                answer.PlayerId,
                answer.QuestionId
            );

            // Nếu đã có câu trả lời thì từ chối ghi nhận lại.
            if (!_answers.TryAdd(key, choice))
            {
                return ProtocolConstants.StatusDuplicate;
            }

            // Chỉ xác nhận đã nhận, chưa công bố đúng sai.
            return ProtocolConstants.StatusAccepted;
        }
    }

    // 5. Khóa câu hỏi và tính điểm khi hết giờ.
    public IReadOnlyList<PlayerResult> CloseQuestion(
        long serverTimeMs)
    {
        lock (_syncRoot)
        {
            if (!_questionOpen)
            {
                throw new InvalidOperationException(
                    "Không có câu hỏi đang mở.");
            }

            if (serverTimeMs < _deadlineMs)
            {
                throw new InvalidOperationException(
                    "Chưa đến thời điểm khóa câu hỏi.");
            }

            _questionOpen = false;

            var results = new List<PlayerResult>();

            foreach (string playerId in _scores.Keys.ToArray())
            {
                var key = (GameId, playerId, _questionId);

                _answers.TryGetValue(key, out string? choice);

                bool correct = choice == _correctChoice;

                // Đúng cộng 1, sai hoặc không trả lời cộng 0.
                int roundScore = correct ? 1 : 0;

                _scores[playerId] += roundScore;

                results.Add(new PlayerResult(
                    GameId,
                    playerId,
                    _questionId,
                    choice,
                    _correctChoice,
                    correct,
                    roundScore,
                    _scores[playerId]
                ));
            }

            return results.AsReadOnly();
        }
    }

    // 6. Lấy tổng điểm của một người chơi.
    public int GetScore(string playerId)
    {
        lock (_syncRoot)
        {
            return _scores[playerId];
        }
    }

    // 7. Lấy bản sao bảng điểm toàn trận.
    public IReadOnlyDictionary<string, int> GetScores()
    {
        lock (_syncRoot)
        {
            return new Dictionary<string, int>(_scores);
        }
    }
}