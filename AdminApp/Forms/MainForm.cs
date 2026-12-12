using AdminApp.Api;
using AdminApp.Infrastructure;
using AdminApp.Pages;

namespace AdminApp.Forms;

/// <summary>
/// Khung chính: thanh trên (tên người dùng, Đăng xuất), menu trái theo vai trò (BR-17), khung nội dung.
/// Muốn thêm màn hình mới: viết một lớp kế thừa PageBase rồi thay dòng tương ứng trong BuildMenu().
/// </summary>
public sealed class MainForm : Form
{
    private sealed record MenuEntry(string Title, string[] Roles, Func<PageBase> Create);

    private readonly IApiClient _api;
    private readonly Panel _content = new() { Dock = DockStyle.Fill };
    private readonly FlowLayoutPanel _menu = new()
    {
        Dock = DockStyle.Left, Width = 210, FlowDirection = FlowDirection.TopDown, WrapContents = false,
        Padding = new Padding(8), BackColor = Color.FromArgb(240, 242, 245)
    };
    private readonly List<(Button Button, MenuEntry Entry)> _buttons = new();

    /// <summary>true nếu đóng form do bấm "Đăng xuất" / hết phiên: Program sẽ mở lại màn hình đăng nhập.</summary>
    public bool LoggedOut { get; private set; }

    public MainForm(IApiClient api)
    {
        _api = api;
        var user = api.Session.User!;

        Text = "Quản lý máy bán nước thông minh";
        ClientSize = new Size(1100, 680);
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);

        var lblUser = new Label
        {
            Text = $"{user.FullName} ({user.Username})",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold)
        };
        var btnLogout = new Button { Text = "Đăng xuất", Dock = DockStyle.Right, Width = 110 };
        var topBar = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(12, 6, 8, 6), BackColor = Color.White };
        topBar.Controls.Add(lblUser);
        topBar.Controls.Add(btnLogout);

        // Thứ tự dock: Fill thêm trước, rồi Left, rồi Top.
        Controls.Add(_content);
        Controls.Add(_menu);
        Controls.Add(topBar);

        btnLogout.Click += (_, _) => SignOut();
        _api.SessionExpired += OnSessionExpired;
        FormClosed += (_, _) => _api.SessionExpired -= OnSessionExpired;

        BuildMenu(user.Role);
        Shown += (_, _) =>
        {
            if (_buttons.Count > 0) ShowPage(_buttons[0].Button, _buttons[0].Entry);
        };
    }

    // ----- Menu theo vai trò (File 1, BR-17) -----
    private void BuildMenu(string role)
    {
        var all = new List<MenuEntry>
        {
            new("Sản phẩm", new[] { Roles.Admin },
                () => new ProductsPage(_api)),

            new("Máy và khay", new[] { Roles.Admin },
                () => new MachinesPage(_api)),

            new("Cảnh báo", new[] { Roles.Admin, Roles.Staff },
                () => new AlertsPage(_api)),

            new("Tiếp hàng", new[] { Roles.Admin },
                () => new RestockPage(_api)),

            new("Phiếu tiếp hàng của tôi", new[] { Roles.Staff },
                () => new RestockPage(_api)),

            new("Đơn hàng", new[] { Roles.Admin, Roles.Staff },
                () => new OrdersPage(_api)),

            new("Báo cáo doanh thu", new[] { Roles.Admin },
                () => new ReportPage(_api)),
        };

        foreach (var entry in all.Where(m => m.Roles.Contains(role)))
        {
            var btn = new Button
            {
                Text = entry.Title,
                Width = 190, Height = 42,
                TextAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (_, _) => ShowPage(btn, entry);
            _menu.Controls.Add(btn);
            _buttons.Add((btn, entry));
        }
    }

    private async void ShowPage(Button clicked, MenuEntry entry)
    {
        foreach (var (b, _) in _buttons) b.BackColor = b == clicked ? Color.FromArgb(205, 225, 250) : Color.Transparent;

        // Dispose tự gỡ control khỏi collection, nên phải duyệt trên bản sao.
        foreach (var old in _content.Controls.Cast<Control>().ToList()) old.Dispose();

        var page = entry.Create();
        page.Dock = DockStyle.Fill;
        _content.Controls.Add(page);

        await UiHelper.RunAsync(this, page.LoadAsync);
    }

    private void SignOut()
    {
        _api.Logout();
        LoggedOut = true;
        Close();
    }

    private void OnSessionExpired()
    {
        // Có thể được gọi từ luồng khác -> chuyển về luồng giao diện.
        if (IsDisposed) return;
        BeginInvoke(() =>
        {
            if (LoggedOut || IsDisposed) return;
            MessageBox.Show(this, "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.", "Hết phiên",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoggedOut = true;
            Close();
        });
    }
}
