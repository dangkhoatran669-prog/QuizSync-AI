using System.Globalization;
using QuizSync.Client.Networking;
using QuizSync.Shared.Protocol;

namespace QuizSync.Client.UI;

/// <summary>
/// Phòng chơi: hiện câu hỏi theo giờ server, gửi lựa chọn qua UDP,
/// hiện ACK, RESULT và FINISH do server trả về. Không tự tính điểm.
/// </summary>
public sealed class GameForm : Form
{
    private sealed record CurrentQuestion(
        string GameId,
        int QuestionId,
        string Text,
        IReadOnlyDictionary<string, string> Options,
        long StartAtMs,
        long DeadlineMs);

    /// <summary>Bản ghi thời điểm một câu thực sự xuất hiện trên giao diện (giờ server đã hiệu chỉnh).</summary>
    private sealed record DisplayRecord(
        string GameId, int QuestionId, long StartAtMs, long DeadlineMs,
        long DisplayedAtServerMs, long OffsetMs, long RttMs, long StartLatenessMs);

    private static readonly string[] ChoiceKeys = ["A", "B", "C", "D"];

    private readonly QuizConnection _connection;
    private readonly Button[] _optionButtons = new Button[4];
    private readonly ListBox _playersList = new();
    private readonly Label _lblRoomInfo = new();
    private readonly Label _lblClock = new();
    private readonly Label _lblQuestion = new();
    private readonly Label _lblCountdown = new();
    private readonly Label _lblStatus = new();
    private readonly Label _lblResult = new();
    private readonly TextBox _logBox = new();
    private readonly Button _btnLeave = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    private readonly List<DisplayRecord> _displayRecords = new();

    private CurrentQuestion? _currentQuestion;
    private string _questionKey = "";
    private string _lastResultText = "";
    private int _displayState; // 0: chưa có câu, 1: chờ bắt đầu, 2: đang trả lời, 3: đã đóng
    private bool _answerLocked;
    private bool _resultReceived;
    private string _selectedChoice = "";
    private string _shownAtText = "";
    private bool _leaving;
    private bool _fallbackClockShown;
    private bool _disconnectHandled;
    private int _shownClockRound = -1;

    public bool BackToLoginRequested { get; private set; }

    public GameForm(QuizConnection connection)
    {
        _connection = connection;
        BuildUi();

        UpdateRoomInfo();
        Log($"Đã {(connection.IsHost ? "tạo" : "vào")} phòng {connection.RoomId} · người chơi {connection.PlayerId} ({connection.Settings.PlayerName}).");

        _timer.Tick += OnTimerTick;
        _lblClock.Text = "Đang đồng bộ giờ với server...";
        _timer.Start();
        PumpConnection();
    }

    private void BuildUi()
    {
        Text = "QuizSync AI · Phòng chơi";
        Font = new Font("Segoe UI", 10F);
        ClientSize = new Size(900, 710);
        MinimumSize = new Size(820, 670);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Font;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 6 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 86F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 114F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Đầu form: phòng, người chơi, trạng thái đồng bộ giờ.
        var header = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 6) };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _lblRoomInfo.AutoSize = true;
        _lblRoomInfo.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _lblClock.AutoSize = true;
        _lblClock.Anchor = AnchorStyles.Right;
        _lblClock.ForeColor = Color.DimGray;
        _lblClock.Text = "Đang đồng bộ giờ...";
        header.Controls.Add(_lblRoomInfo, 0, 0);
        header.Controls.Add(_lblClock, 1, 0);

        // Danh sách người trong phòng.
        var playersGroup = new GroupBox { Text = "Người trong phòng", Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 4) };
        _playersList.Dock = DockStyle.Fill;
        _playersList.IntegralHeight = false;
        _playersList.FormattingEnabled = true;
        _playersList.Format += (_, e) => { if (e.ListItem is PlayerInfo player) e.Value = FormatPlayer(player); };
        playersGroup.Controls.Add(_playersList);

        // Câu hỏi và bốn lựa chọn.
        var questionGroup = new GroupBox { Text = "Câu hỏi", Dock = DockStyle.Fill, Padding = new Padding(10, 6, 10, 8) };
        var questionLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7 };
        questionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        questionLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        for (int i = 0; i < 4; i++) questionLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        questionLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        questionLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lblQuestion.Dock = DockStyle.Fill;
        _lblQuestion.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _lblQuestion.Text = "Chưa có câu hỏi. Đang chờ chủ phòng bắt đầu...";
        questionLayout.Controls.Add(_lblQuestion, 0, 0);

        for (int i = 0; i < 4; i++)
        {
            var button = new Button
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 3, 0, 3),
                TextAlign = ContentAlignment.MiddleLeft,
                Enabled = false,
                UseVisualStyleBackColor = false,
                Tag = ChoiceKeys[i],
                Text = ChoiceKeys[i],
                Font = new Font("Segoe UI", 10.5F),
            };
            button.Click += OnOptionClicked;
            _optionButtons[i] = button;
            questionLayout.Controls.Add(button, 0, i + 1);
        }

        _lblCountdown.AutoSize = true;
        _lblCountdown.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _lblCountdown.ForeColor = Color.FromArgb(30, 80, 160);
        _lblCountdown.Text = "Chưa bắt đầu";
        _lblStatus.AutoSize = true;
        _lblStatus.MaximumSize = new Size(800, 0);
        _lblStatus.Text = "Chọn đáp án A, B, C hoặc D khi câu hỏi bắt đầu.";
        questionLayout.Controls.Add(_lblCountdown, 0, 5);
        questionLayout.Controls.Add(_lblStatus, 0, 6);
        questionGroup.Controls.Add(questionLayout);

        // Kết quả do server gửi.
        var resultGroup = new GroupBox { Text = "Kết quả từ server", Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 4) };
        _lblResult.Dock = DockStyle.Fill;
        _lblResult.Text = "Chưa có kết quả. Điểm do server tính và gửi về.";
        resultGroup.Controls.Add(_lblResult);

        // Nhật ký ngắn để đối chiếu (không ghi sessionId).
        var logGroup = new GroupBox { Text = "Nhật ký", Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 4) };
        _logBox.Dock = DockStyle.Fill;
        _logBox.Multiline = true;
        _logBox.ReadOnly = true;
        _logBox.ScrollBars = ScrollBars.Vertical;
        _logBox.BackColor = Color.White;
        _logBox.Font = new Font("Consolas", 9F);
        logGroup.Controls.Add(_logBox);

        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
        _btnLeave.Text = "Rời phòng";
        _btnLeave.AutoSize = true;
        _btnLeave.MinimumSize = new Size(140, 36);
        _btnLeave.Click += OnLeaveClicked;
        footer.Controls.Add(_btnLeave);

        root.Controls.Add(header, 0, 0);
        root.Controls.Add(playersGroup, 0, 1);
        root.Controls.Add(questionGroup, 0, 2);
        root.Controls.Add(resultGroup, 0, 3);
        root.Controls.Add(logGroup, 0, 4);
        root.Controls.Add(footer, 0, 5);
        Controls.Add(root);
    }

    private void OnServerMessage(ServerMessage message)
    {
        switch (message.Type)
        {
            case MessageTypes.Roster:
                ShowRoster(message.Players, logChanges: true);
                break;
            case MessageTypes.Question:
                HandleQuestion(message);
                break;
            case MessageTypes.Ack:
                Log($"Nhận ACK câu {message.QuestionId} seq {message.Seq}: {message.Status}" +
                    (string.IsNullOrEmpty(message.Reason) ? "." : $" ({message.Reason})."));
                break;
            case MessageTypes.Result:
                HandleResult(message);
                break;
            case MessageTypes.Finish:
                HandleFinish(message);
                break;
            case MessageTypes.Error:
                _lblStatus.Text = "Server báo lỗi: " + (message.Message ?? "không rõ");
                Log("Lỗi từ server: " + (message.Message ?? "không rõ") + ".");
                break;
            default:
                Log($"Nhận bản tin {message.Type}.");
                break;
        }
    }

    private void OnClockSynced(long offset, long rtt, IReadOnlyList<ClockSample> samples)
    {
        ShowClockSynced(offset, rtt, samples.Count);
        string rttList = samples.Count > 0
            ? string.Join("/", samples.Select(s => s.RttMs.ToString(CultureInfo.InvariantCulture))) + " ms"
            : "không có";
        Log($"Đồng bộ giờ: lệch {offset} ms, RTT {rtt} ms, chọn mẫu RTT nhỏ nhất trong {samples.Count} mẫu (RTT từng mẫu: {rttList}).");
    }

    private void ShowClockSynced(long offset, long rtt, int sampleCount)
    {
        _lblClock.Text = $"Giờ server đã hiệu chỉnh: lệch {offset} ms · RTT {rtt} ms · {sampleCount} mẫu";
    }

    private void HandleQuestion(ServerMessage message)
    {
        string key = $"{message.GameId}:{message.QuestionId}";
        if (key == _questionKey)
        {
            Log($"Bỏ qua QUESTION lặp lại cho câu {message.QuestionId}.");
            return;
        }

        _questionKey = key;
        long now = _connection.ServerNowMs;
        long startAt = message.StartAtMs ?? now;
        long deadline = message.DeadlineMs ?? startAt + 30000;
        if (deadline < startAt) deadline = startAt;

        _currentQuestion = new CurrentQuestion(
            message.GameId ?? "",
            message.QuestionId ?? 0,
            message.Text ?? "",
            message.Options ?? new Dictionary<string, string>(),
            startAt,
            deadline);
        _answerLocked = false;
        _resultReceived = false;
        _selectedChoice = "";
        _shownAtText = "";
        _displayState = 1;
        ResetOptions();
        _lblQuestion.Text = $"Câu {_currentQuestion.QuestionId} sắp bắt đầu...";
        _lastResultText = "";
        _lblResult.Text = "Chưa có kết quả. Điểm do server tính và gửi về.";
        _lblStatus.Text = "Chuẩn bị trả lời. Các lựa chọn sẽ mở khi câu hỏi bắt đầu.";
        Log($"Nhận câu {_currentQuestion.QuestionId} (game {_currentQuestion.GameId}), bắt đầu sau {Math.Max(0, startAt - now)} ms.");
        UpdateQuestionState(now);
    }

    private void ResetOptions()
    {
        for (int i = 0; i < _optionButtons.Length; i++)
        {
            var button = _optionButtons[i];
            button.Enabled = false;
            button.BackColor = SystemColors.Control;
            button.ForeColor = SystemColors.ControlText;
            button.Text = ChoiceKeys[i];
        }
    }

    private void UpdateQuestionState(long now)
    {
        if (_currentQuestion is null) return;
        if (_displayState == 1)
        {
            // Chưa có độ lệch giờ thì chưa thể hiện câu đúng startAtMs; chờ đo xong (hoặc hết vòng đo đầu).
            if (!_connection.HasClockOffset && !_connection.ClockSyncFinished)
            {
                _lblCountdown.Text = "Đang đồng bộ giờ với server...";
                return;
            }
            if (now >= _currentQuestion.StartAtMs) RevealQuestion(now);
        }
        if (_displayState == 2 && now >= _currentQuestion.DeadlineMs) CloseQuestion();
    }

    private void RevealQuestion(long now)
    {
        var question = _currentQuestion!;
        _displayState = 2;
        _shownAtText = FormatServerTime(now);
        _displayRecords.Add(new DisplayRecord(
            question.GameId, question.QuestionId, question.StartAtMs, question.DeadlineMs,
            now, _connection.ClockOffsetMs, _connection.RttMs, now - question.StartAtMs));
        _lblQuestion.Text = question.Text;
        for (int i = 0; i < _optionButtons.Length; i++)
        {
            string key = ChoiceKeys[i];
            var button = _optionButtons[i];
            if (question.Options.TryGetValue(key, out string? text))
            {
                button.Text = $"{key}. {text}";
                button.Enabled = !_answerLocked;
            }
            else
            {
                button.Text = key;
                button.Enabled = false;
            }
        }
        _lblStatus.Text = "Chọn một đáp án A, B, C hoặc D.";
        Log($"Hiển thị câu {question.QuestionId} lúc {_shownAtText} (giờ server đã hiệu chỉnh, ms {now}; startAtMs {question.StartAtMs}, trễ {(now - question.StartAtMs).ToString("+#;-#;0", CultureInfo.InvariantCulture)} ms; offset {_connection.ClockOffsetMs} ms, RTT {_connection.RttMs} ms).");
    }

    private void CloseQuestion()
    {
        _displayState = 3;
        foreach (var button in _optionButtons) button.Enabled = false;
        _lblCountdown.Text = _shownAtText.Length > 0 ? $"Hết giờ · Hiện lúc {_shownAtText}" : "Hết giờ";
        _lblStatus.Text = _answerLocked
            ? "Hết giờ. Đang chờ kết quả từ server..."
            : "Hết giờ. Bạn chưa trả lời câu này.";
        Log($"Đóng câu {_currentQuestion?.QuestionId} lúc {FormatServerTime(_connection.ServerNowMs)} (giờ server đã hiệu chỉnh).");
    }

    private static string FormatServerTime(long unixMs) =>
        DateTimeOffset.FromUnixTimeMilliseconds(unixMs).ToLocalTime().ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);

    private void OnTimerTick(object? sender, EventArgs e)
    {
        PumpConnection();
        long now = _connection.ServerNowMs;
        UpdateQuestionState(now);
        UpdateCountdown(now);
    }

    /// <summary>Lấy bản tin đã nhận trên luồng mạng và cập nhật giao diện trên luồng UI.</summary>
    private void PumpConnection()
    {
        while (_connection.TryTakeMessage(out var message)) OnServerMessage(message);

        if (_connection.HasClockOffset)
        {
            int round = _connection.ClockRound;
            if (_shownClockRound != round)
            {
                _shownClockRound = round;
                OnClockSynced(_connection.ClockOffsetMs, _connection.RttMs, _connection.ClockSamples);
            }
        }
        else if (_connection.ClockSyncFinished && !_fallbackClockShown)
        {
            _fallbackClockShown = true;
            _lblClock.Text = "Chưa đồng bộ được giờ với server; đang dùng giờ máy.";
        }

        if (!_connection.IsConnected && !_leaving && !_disconnectHandled)
        {
            _disconnectHandled = true;
            OnDisconnected(_connection.DisconnectReason ?? "Mất kết nối tới server.");
        }
    }

    private void UpdateCountdown(long now)
    {
        if (_currentQuestion is null) return;
        if (_displayState == 1)
        {
            double seconds = Math.Max(0, _currentQuestion.StartAtMs - now) / 1000.0;
            _lblCountdown.Text = $"Bắt đầu sau {seconds.ToString("0.0", CultureInfo.InvariantCulture)} giây";
        }
        else if (_displayState == 2)
        {
            double seconds = Math.Max(0, _currentQuestion.DeadlineMs - now) / 1000.0;
            string shown = _shownAtText.Length > 0 ? $" · Hiện lúc {_shownAtText}" : "";
            _lblCountdown.Text = $"Còn {seconds.ToString("0.0", CultureInfo.InvariantCulture)} giây{shown}";
        }
    }

    private async void OnOptionClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || _currentQuestion is null || _displayState != 2 || _answerLocked) return;

        var question = _currentQuestion;
        // Khóa theo deadlineMs bằng giờ server đã hiệu chỉnh, không chờ nhịp timer.
        long clickedAt = _connection.ServerNowMs;
        if (clickedAt < question.StartAtMs || clickedAt >= question.DeadlineMs)
        {
            CloseQuestion();
            return;
        }

        string choice = (string)button.Tag!;
        _selectedChoice = choice;
        _answerLocked = true;
        foreach (var option in _optionButtons) option.Enabled = false;
        button.BackColor = Color.FromArgb(198, 239, 206);
        _lblStatus.Text = $"Đã chọn {choice}. Đang gửi đáp án qua UDP...";
        Log($"Gửi lựa chọn {choice} cho câu {question.QuestionId} qua UDP.");

        try
        {
            var result = await _connection.SendAnswerAsync(question.GameId, question.QuestionId, choice, question.DeadlineMs);
            string ackText = result.HasAck
                ? $"ACK {result.AckStatus}{(string.IsNullOrEmpty(result.AckReason) ? "" : $" ({result.AckReason})")}."
                : $"chưa có ACK{(result.TransportError is null ? "" : " · lỗi UDP: " + result.TransportError)}.";
            Log($"ANSWER câu {question.QuestionId}: seq {result.Seq}, gửi {result.Attempts} lần, {ackText}");

            if (ReferenceEquals(question, _currentQuestion) && !_resultReceived)
                _lblStatus.Text = DescribeAnswerResult(choice, result);
        }
        catch (Exception ex)
        {
            Log($"Lỗi gửi đáp án câu {question.QuestionId}: {ex.Message}");
            if (ReferenceEquals(question, _currentQuestion))
                _lblStatus.Text = "Không gửi được đáp án: " + ex.Message;
        }
        finally
        {
            if (ReferenceEquals(question, _currentQuestion) && _displayState == 3 && !_resultReceived)
                _lblStatus.Text = _lblStatus.Text.Replace("Đang chờ kết quả từ server...", "Chờ công bố kết quả...");
        }
    }

    private static string DescribeAnswerResult(string choice, AnswerSendResult result)
    {
        if (!result.HasAck)
        {
            string reason = result.TransportError is null
                ? $"Chưa nhận được xác nhận sau {result.Attempts} lần gửi (seq {result.Seq})."
                : $"Không gửi được gói UDP: {result.TransportError}";
            return reason + " Điểm sẽ do server quyết định.";
        }

        return result.AckStatus switch
        {
            ProtocolConstants.StatusAccepted => $"Server đã nhận đáp án {choice} (accepted, seq {result.Seq}). Chờ công bố kết quả...",
            ProtocolConstants.StatusDuplicate => $"Server báo gói trùng (duplicate, seq {result.Seq}). Đáp án đầu tiên vẫn được giữ.",
            ProtocolConstants.StatusLate => $"Server báo đáp án đến trễ (late, seq {result.Seq}).",
            ProtocolConstants.StatusInvalid => $"Server báo đáp án không hợp lệ (invalid, seq {result.Seq})" +
                (string.IsNullOrEmpty(result.AckReason) ? "." : $": {result.AckReason}."),
            _ => $"Server phản hồi trạng thái '{result.AckStatus}' (seq {result.Seq}).",
        };
    }

    private void HandleResult(ServerMessage message)
    {
        if (_currentQuestion is not null && message.QuestionId.HasValue && message.QuestionId.Value != _currentQuestion.QuestionId)
        {
            Log($"RESULT câu {message.QuestionId}: điểm {message.Score?.ToString() ?? "?"}.");
            return;
        }

        _displayState = 3;
        _resultReceived = true;
        foreach (var button in _optionButtons) button.Enabled = false;
        _lblCountdown.Text = _shownAtText.Length > 0 ? $"Đã có kết quả · Hiện lúc {_shownAtText}" : "Đã có kết quả";
        long resultAt = _connection.ServerNowMs;

        var parts = new List<string>();
        if (message.Correct.HasValue) parts.Add(message.Correct.Value ? "Đúng" : "Sai");
        string yourChoice = !string.IsNullOrEmpty(message.YourChoice) ? message.YourChoice : _selectedChoice;
        if (!string.IsNullOrEmpty(yourChoice)) parts.Add($"Bạn chọn: {yourChoice}");
        if (!string.IsNullOrEmpty(message.CorrectChoice)) parts.Add($"Đáp án đúng: {message.CorrectChoice}");
        if (message.RoundScore.HasValue) parts.Add($"Điểm câu này: {(message.RoundScore.Value > 0 ? "+" : "")}{message.RoundScore.Value}");
        if (message.Score.HasValue) parts.Add($"Điểm của bạn: {message.Score.Value}");

        string summary = parts.Count > 0 ? string.Join(" · ", parts) : "Server đã gửi kết quả.";
        if (!string.IsNullOrWhiteSpace(message.Explanation)) summary += Environment.NewLine + "Giải thích: " + message.Explanation;
        string shownLine = _shownAtText.Length > 0 ? $"Câu {message.QuestionId} hiện lúc {_shownAtText} (giờ server đã hiệu chỉnh)." + Environment.NewLine : "";
        _lastResultText = summary;
        _lblResult.Text = shownLine + summary;
        _lblStatus.Text = _answerLocked ? "Đã nhận kết quả từ server." : "Hết giờ. Bạn chưa trả lời câu này.";
        Log($"Nhận RESULT câu {message.QuestionId} lúc {FormatServerTime(resultAt)} (giờ server đã hiệu chỉnh): {(parts.Count > 0 ? string.Join(" · ", parts) : "không có trường điểm")}.");
    }

    private void HandleFinish(ServerMessage message)
    {
        _displayState = 3;
        foreach (var button in _optionButtons) button.Enabled = false;
        _lblCountdown.Text = _shownAtText.Length > 0 ? $"Kết thúc · Hiện lúc {_shownAtText}" : "Kết thúc";
        long finishAt = _connection.ServerNowMs;

        if (message.Ranking.Count == 0)
        {
            string endText = "Trận đấu đã kết thúc." + (string.IsNullOrWhiteSpace(message.Message) ? "" : " " + message.Message);
            _lblResult.Text = _lastResultText.Length > 0 ? _lastResultText + Environment.NewLine + endText : endText;
            Log($"Nhận FINISH lúc {FormatServerTime(finishAt)} (giờ server đã hiệu chỉnh): trận đấu kết thúc (server không gửi bảng hạng).");
            return;
        }

        var lines = new List<string>();
        for (int i = 0; i < message.Ranking.Count; i++)
        {
            var entry = message.Ranking[i];
            int rank = entry.Rank ?? i + 1;
            string name = string.IsNullOrWhiteSpace(entry.Name) ? entry.PlayerId ?? "?" : entry.Name;
            string score = entry.Score.HasValue ? $" – {entry.Score.Value} điểm" : "";
            lines.Add($"#{rank} {name}{score}");
        }
        // Giữ lại dòng RESULT để người chơi kịp đọc điểm câu này và giải thích.
        string rankingText = "Bảng hạng cuối trận: " + string.Join(" · ", lines);
        _lblResult.Text = _lastResultText.Length > 0 ? _lastResultText + Environment.NewLine + rankingText : rankingText;
        _lblStatus.Text = "Trận đấu đã kết thúc. Điểm và xếp hạng do server gửi về.";
        Log($"Nhận FINISH lúc {FormatServerTime(finishAt)} (giờ server đã hiệu chỉnh): " + string.Join(" | ", lines) + ".");
    }

    private void OnDisconnected(string reason)
    {
        if (_leaving) return;
        _fallbackClockShown = true;
        _lblClock.Text = "Mất kết nối";
        _lblStatus.Text = "Mất kết nối tới server. Bấm Quay lại kết nối để vào phòng khác.";
        foreach (var button in _optionButtons) button.Enabled = false;
        if (_displayState == 1 || _displayState == 2) _displayState = 3;
        _btnLeave.Text = "Quay lại kết nối";
        BackToLoginRequested = true;
        Log("Mất kết nối: " + reason);
    }

    private async void OnLeaveClicked(object? sender, EventArgs e)
    {
        if (_leaving) return;
        _leaving = true;
        _btnLeave.Enabled = false;
        _timer.Stop();
        try
        {
            if (_connection.IsConnected)
            {
                Log("Rời phòng.");
                await _connection.LeaveAsync();
            }
        }
        catch { }
        BackToLoginRequested = true;
        Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        _timer.Dispose();
        _connection.Dispose();
        base.OnFormClosed(e);
    }

    private void UpdateRoomInfo()
    {
        _lblRoomInfo.Text = $"Phòng {_connection.RoomId} · {_connection.Settings.PlayerName} ({_connection.PlayerId})" +
            (_connection.IsHost ? " · chủ phòng" : "");
    }

    private void ShowRoster(IReadOnlyList<PlayerInfo> players, bool logChanges)
    {
        _playersList.BeginUpdate();
        _playersList.Items.Clear();
        foreach (var player in players) _playersList.Items.Add(player);
        _playersList.EndUpdate();

        if (!logChanges) return;
        if (players.Count == 0)
        {
            Log("Danh sách người chơi trống.");
            return;
        }
        Log($"Danh sách người chơi ({players.Count}): " + string.Join(", ", players.Select(FormatPlayer)) + ".");
    }

    private string FormatPlayer(PlayerInfo player)
    {
        bool isSelf = !string.IsNullOrEmpty(player.PlayerId) && player.PlayerId == _connection.PlayerId;
        string name = string.IsNullOrWhiteSpace(player.Name) ? player.PlayerId : player.Name;
        string suffix = isSelf ? " (bạn)" : "";
        return string.IsNullOrEmpty(player.PlayerId) ? $"{name}{suffix}" : $"{name}{suffix} · {player.PlayerId}";
    }

    private void Log(string message)
    {
        string line = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
        if (_logBox.InvokeRequired)
        {
            _logBox.BeginInvoke(() => AppendLog(line));
            return;
        }
        AppendLog(line);
    }

    private void AppendLog(string line)
    {
        if (_logBox.IsDisposed) return;
        if (_logBox.TextLength > 0) _logBox.AppendText(Environment.NewLine);
        _logBox.AppendText(line);
    }
}
