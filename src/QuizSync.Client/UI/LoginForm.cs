using System.Globalization;
using System.Net.Sockets;
using QuizSync.Client.Networking;
using QuizSync.Shared.Protocol;

namespace QuizSync.Client.UI;

/// <summary>Màn hình nhập IP, cổng, tên và chọn tạo hoặc vào phòng.</summary>
public sealed class LoginForm : Form
{
    private readonly TextBox _txtHost = new() { Dock = DockStyle.Fill };
    private readonly TextBox _txtTcpPort = new() { Dock = DockStyle.Fill };
    private readonly TextBox _txtUdpPort = new() { Dock = DockStyle.Fill };
    private readonly TextBox _txtName = new() { Dock = DockStyle.Fill, MaxLength = 40 };
    private readonly TextBox _txtRoom = new() { Dock = DockStyle.Fill };
    private readonly Label _lblStatus = new();
    private readonly Button _btnCreate = new() { Text = "Tạo phòng", AutoSize = true, MinimumSize = new Size(150, 40) };
    private readonly Button _btnJoin = new() { Text = "Vào phòng", AutoSize = true, MinimumSize = new Size(150, 40) };
    private bool _busy;

    public QuizConnection? Connection { get; private set; }
    public ConnectionSettings? CurrentSettings { get; private set; }

    public LoginForm(ConnectionSettings? initial = null)
    {
        BuildUi();
        ApplySettings(initial ?? ConnectionSettings.Default);
        _btnCreate.Click += async (_, _) => await ConnectAsync(isHost: true);
        _btnJoin.Click += async (_, _) => await ConnectAsync(isHost: false);
        AcceptButton = _btnJoin;
        Shown += (_, _) => _txtName.Focus();
    }

    private void BuildUi()
    {
        Text = "QuizSync AI · Kết nối";
        Font = new Font("Segoe UI", 10F);
        ClientSize = new Size(520, 400);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.Font;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 6 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (int i = 0; i < 6; i++) root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        AddRow(root, 0, "IP server", _txtHost);
        AddRow(root, 1, "Cổng TCP", _txtTcpPort);
        AddRow(root, 2, "Cổng UDP", _txtUdpPort);
        AddRow(root, 3, "Tên người chơi", _txtName);
        AddRow(root, 4, "Mã phòng (vào phòng)", _txtRoom);

        _txtHost.PlaceholderText = "127.0.0.1 hoặc IP LAN của máy chủ";
        _txtTcpPort.PlaceholderText = ProtocolConstants.DefaultTcpPort.ToString(CultureInfo.InvariantCulture);
        _txtUdpPort.PlaceholderText = ProtocolConstants.DefaultUdpPort.ToString(CultureInfo.InvariantCulture);
        _txtName.PlaceholderText = "Ví dụ: An";
        _txtRoom.PlaceholderText = "Bỏ trống khi tạo phòng";

        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            Margin = new Padding(0, 10, 0, 0),
        };

        var hint = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(470, 0),
            ForeColor = Color.DimGray,
            Margin = new Padding(0, 0, 0, 8),
            Text = "Tạo phòng: nhập tên và IP server. Vào phòng: nhập thêm mã phòng của chủ phòng. Cổng mặc định TCP 9121, UDP 9122.",
        };

        _lblStatus.AutoSize = true;
        _lblStatus.MaximumSize = new Size(470, 0);
        _lblStatus.Margin = new Padding(0, 0, 0, 10);
        _lblStatus.ForeColor = Color.FromArgb(30, 60, 120);
        _lblStatus.Text = "Nhập thông tin kết nối rồi bấm Tạo phòng hoặc Vào phòng.";

        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        buttons.Controls.Add(_btnJoin);
        buttons.Controls.Add(_btnCreate);

        bottom.Controls.Add(hint);
        bottom.Controls.Add(_lblStatus);
        bottom.Controls.Add(buttons);
        root.Controls.Add(bottom, 0, 5);
        root.SetColumnSpan(bottom, 2);

        Controls.Add(root);
    }

    private static void AddRow(TableLayoutPanel root, int row, string labelText, Control input)
    {
        var label = new Label { Text = labelText, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 12, 6) };
        root.Controls.Add(label, 0, row);
        input.Margin = new Padding(0, 4, 0, 4);
        root.Controls.Add(input, 1, row);
    }

    private void ApplySettings(ConnectionSettings settings)
    {
        _txtHost.Text = settings.Host;
        _txtTcpPort.Text = settings.TcpPort.ToString(CultureInfo.InvariantCulture);
        _txtUdpPort.Text = settings.UdpPort.ToString(CultureInfo.InvariantCulture);
        _txtName.Text = settings.PlayerName;
        _txtRoom.Text = settings.RoomCode ?? "";
    }

    private bool TryBuildSettings(bool isHost, out ConnectionSettings settings, out string? error)
    {
        settings = ConnectionSettings.Default;
        error = null;

        string host = _txtHost.Text.Trim();
        string name = _txtName.Text.Trim();
        string room = _txtRoom.Text.Trim();

        if (host.Length == 0) { error = "Hãy nhập địa chỉ IP hoặc tên server."; return false; }
        if (!int.TryParse(_txtTcpPort.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int tcpPort) || tcpPort < 1 || tcpPort > 65535)
        { error = "Cổng TCP phải là số từ 1 đến 65535."; return false; }
        if (!int.TryParse(_txtUdpPort.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int udpPort) || udpPort < 1 || udpPort > 65535)
        { error = "Cổng UDP phải là số từ 1 đến 65535."; return false; }
        if (name.Length == 0) { error = "Hãy nhập tên người chơi."; return false; }
        if (!isHost && room.Length == 0) { error = "Hãy nhập mã phòng để vào phòng."; return false; }

        settings = new ConnectionSettings(host, tcpPort, udpPort, name, isHost ? null : room);
        return true;
    }

    private async Task ConnectAsync(bool isHost)
    {
        if (_busy) return;
        if (!TryBuildSettings(isHost, out var settings, out string? validationError))
        {
            ShowStatus(validationError!, isError: true);
            return;
        }

        _busy = true;
        SetInputsEnabled(false);
        UseWaitCursor = true;
        ShowStatus(isHost
            ? $"Đang tạo phòng tại {settings.Host}:{settings.TcpPort}..."
            : $"Đang vào phòng tại {settings.Host}:{settings.TcpPort}...", isError: false);

        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var connection = await QuizConnection.OpenAsync(settings, isHost, timeout.Token);
            Connection = connection;
            CurrentSettings = settings;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (OperationCanceledException)
        {
            ShowStatus($"Hết thời gian kết nối tới {settings.Host}:{settings.TcpPort}. Kiểm tra server đã chạy chưa.", true);
        }
        catch (SocketException ex)
        {
            ShowStatus(DescribeSocketError(ex, settings), true);
        }
        catch (TimeoutException ex)
        {
            ShowStatus(ex.Message, true);
        }
        catch (Exception ex)
        {
            ShowStatus("Không kết nối được: " + ex.Message, true);
        }
        finally
        {
            UseWaitCursor = false;
            _busy = false;
            if (!IsDisposed && DialogResult != DialogResult.OK) SetInputsEnabled(true);
        }
    }

    private static string DescribeSocketError(SocketException ex, ConnectionSettings settings)
    {
        return ex.SocketErrorCode switch
        {
            SocketError.ConnectionRefused => $"Không kết nối được tới server {settings.Host}:{settings.TcpPort}. Server chưa chạy hoặc IP/cổng chưa đúng.",
            SocketError.HostNotFound or SocketError.NoData or SocketError.TryAgain => $"Không tìm thấy địa chỉ server '{settings.Host}'.",
            SocketError.TimedOut => $"Hết thời gian kết nối tới server {settings.Host}:{settings.TcpPort}.",
            SocketError.NetworkUnreachable or SocketError.HostUnreachable => $"Không tới được mạng của server {settings.Host}.",
            _ => $"Lỗi mạng ({ex.SocketErrorCode}): {ex.Message}",
        };
    }

    private void SetInputsEnabled(bool enabled)
    {
        _txtHost.Enabled = enabled;
        _txtTcpPort.Enabled = enabled;
        _txtUdpPort.Enabled = enabled;
        _txtName.Enabled = enabled;
        _txtRoom.Enabled = enabled;
        _btnCreate.Enabled = enabled;
        _btnJoin.Enabled = enabled;
    }

    private void ShowStatus(string text, bool isError)
    {
        _lblStatus.ForeColor = isError ? Color.Firebrick : Color.FromArgb(30, 60, 120);
        _lblStatus.Text = text;
    }
}
