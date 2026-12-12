using AdminApp.Api;

namespace AdminApp.Forms;

/// <summary>UC01 - Đăng nhập. Giao diện dựng bằng code nên không có file Designer.</summary>
public sealed class LoginForm : Form
{
    private readonly IApiClient _api;
    private readonly TextBox _txtUser = new() { Dock = DockStyle.Fill };
    private readonly TextBox _txtPass = new() { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
    private readonly Button _btnLogin = new() { Text = "Đăng nhập", Dock = DockStyle.Fill, Height = 34 };
    private readonly Label _lblError = new() { Dock = DockStyle.Fill, ForeColor = Color.Firebrick, AutoSize = false };

    public LoginForm(IApiClient api)
    {
        _api = api;

        Text = "Đăng nhập - Quản lý máy bán nước";
        ClientSize = new Size(380, 250);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);
        AcceptButton = _btnLogin;

        var title = new Label
        {
            Text = "QUẢN LÝ MÁY BÁN NƯỚC",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        };
        var endpoint = new Label
        {
            Text = "Server: " + api.Endpoint,
            Dock = DockStyle.Fill,
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 8F),
            TextAlign = ContentAlignment.MiddleCenter
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 10, 20, 10),
            ColumnCount = 2,
            RowCount = 6
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // tiêu đề
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36)); // user
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36)); // pass
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); // nút
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // lỗi
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // endpoint

        layout.Controls.Add(title, 0, 0);
        layout.SetColumnSpan(title, 2);
        layout.Controls.Add(new Label { Text = "Tài khoản", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        layout.Controls.Add(_txtUser, 1, 1);
        layout.Controls.Add(new Label { Text = "Mật khẩu", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        layout.Controls.Add(_txtPass, 1, 2);
        layout.Controls.Add(_btnLogin, 1, 3);
        layout.Controls.Add(_lblError, 0, 4);
        layout.SetColumnSpan(_lblError, 2);
        layout.Controls.Add(endpoint, 0, 5);
        layout.SetColumnSpan(endpoint, 2);

        Controls.Add(layout);

        _btnLogin.Click += OnLoginClick;
        Shown += (_, _) => _txtUser.Focus();
    }

    private async void OnLoginClick(object? sender, EventArgs e)
    {
        _lblError.Text = "";
        if (string.IsNullOrWhiteSpace(_txtUser.Text) || string.IsNullOrEmpty(_txtPass.Text))
        {
            _lblError.Text = "Vui lòng nhập tài khoản và mật khẩu.";
            return;
        }

        _btnLogin.Enabled = false;
        UseWaitCursor = true;
        try
        {
            await _api.LoginAsync(_txtUser.Text.Trim(), _txtPass.Text);
            DialogResult = DialogResult.OK;
        }
        catch (ApiException ex)
        {
            _lblError.Text = ex.Message; // INVALID_CREDENTIALS, ACCOUNT_DISABLED, lỗi mạng...
            _txtPass.SelectAll();
            _txtPass.Focus();
        }
        catch (Exception ex)
        {
            _lblError.Text = "Có lỗi không mong muốn: " + ex.Message;
        }
        finally
        {
            UseWaitCursor = false;
            _btnLogin.Enabled = true;
        }
    }
}
