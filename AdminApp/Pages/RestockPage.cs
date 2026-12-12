using System.ComponentModel;
using AdminApp.Api;
using AdminApp.Forms;
using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Pages;

/// <summary>
/// UC03 + UC08 - Tiếp hàng.
/// Admin: nửa trên là máy cần tiếp hàng (khẩn nhất ở trên) để tạo phiếu; nửa dưới là danh sách phiếu (xem, nhận, xác nhận, hủy).
/// Nhân viên: chỉ thấy danh sách phiếu của mình (xem, nhận, xác nhận).
/// </summary>
public sealed class RestockPage : PageBase
{
    private readonly IApiClient _api;
    private readonly bool _isAdmin;

    private readonly DataGridView _suggestGrid = new();
    private readonly DataGridView _ticketGrid = new();
    private readonly BindingSource _suggestions = new();
    private readonly BindingSource _tickets = new();
    private readonly ComboBox _cboStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private bool _suppress;

    public RestockPage(IApiClient api)
    {
        _api = api;
        _isAdmin = api.Session.IsAdmin;

        _cboStatus.Items.Add(new ComboItem<string?>(null, "Tất cả"));
        foreach (var s in new[] { TicketStatus.Open, TicketStatus.InProgress, TicketStatus.Done, TicketStatus.Cancelled })
            _cboStatus.Items.Add(new ComboItem<string?>(s, Labels.TicketStatusText(s)));
        _cboStatus.SelectedIndex = 0;
        _cboStatus.SelectedIndexChanged += async (_, _) =>
        {
            if (_suppress) return;
            await UiHelper.RunAsync(this, LoadTicketsAsync);
        };

        var ticketPanel = BuildTicketPanel();

        if (_isAdmin)
        {
            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            split.Panel1.Controls.Add(BuildSuggestionPanel());
            split.Panel2.Controls.Add(ticketPanel);
            Controls.Add(split);
            Load += (_, _) =>
            {
                if (Height > 300) split.SplitterDistance = Height * 2 / 5;
            };
        }
        else
        {
            Controls.Add(ticketPanel);
        }
    }

    private Panel BuildSuggestionPanel()
    {
        var title = new Label
        {
            Text = "Máy cần tiếp hàng (khẩn nhất ở trên)",
            AutoSize = true,
            Padding = new Padding(0, 7, 14, 0),
            Font = new Font("Segoe UI", 10F, FontStyle.Bold)
        };
        var btnRefresh = new Button { Text = "Làm mới", AutoSize = true };
        var btnCreate = new Button { Text = "Tạo phiếu cho máy đã chọn", AutoSize = true };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        bar.Controls.AddRange(new Control[] { title, btnRefresh, btnCreate });

        UiHelper.StyleGrid(_suggestGrid);
        _suggestGrid.DataSource = _suggestions;
        UiHelper.AddTextColumn(_suggestGrid, nameof(RestockSuggestion.MachineCode), "Mã máy", 20);
        UiHelper.AddTextColumn(_suggestGrid, nameof(RestockSuggestion.OutOfStockTrays), "Khay hết hàng", 25, alignRight: true);
        UiHelper.AddTextColumn(_suggestGrid, nameof(RestockSuggestion.LowStockTrays), "Khay sắp hết", 25, alignRight: true);
        UiHelper.AddTextColumn(_suggestGrid, nameof(RestockSuggestion.NeedCount), "Tổng khay cần châm", 30, alignRight: true);

        btnRefresh.Click += async (_, _) => await UiHelper.RunAsync(this, LoadAsync);
        btnCreate.Click += async (_, _) => await UiHelper.RunAsync(this, CreateTicketAsync);
        _suggestGrid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await UiHelper.RunAsync(this, CreateTicketAsync); };

        var panel = new Panel { Dock = DockStyle.Fill };
        panel.Controls.Add(_suggestGrid);
        panel.Controls.Add(bar);
        return panel;
    }

    private Panel BuildTicketPanel()
    {
        var btnRefresh = new Button { Text = "Làm mới", AutoSize = true };
        var btnDetail = new Button { Text = "Xem chi tiết", AutoSize = true };
        var btnStart = new Button { Text = "Nhận phiếu", AutoSize = true };
        var btnConfirm = new Button { Text = "Xác nhận đã châm", AutoSize = true };
        var btnCancel = new Button { Text = "Hủy phiếu", AutoSize = true, Visible = _isAdmin };

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        bar.Controls.Add(new Label
        {
            Text = _isAdmin ? "Phiếu tiếp hàng:" : "Phiếu tiếp hàng của tôi:",
            AutoSize = true,
            Padding = new Padding(0, 7, 8, 0),
            Font = new Font("Segoe UI", 10F, FontStyle.Bold)
        });
        bar.Controls.Add(_cboStatus);
        bar.Controls.AddRange(new Control[] { btnRefresh, btnDetail, btnStart, btnConfirm, btnCancel });

        UiHelper.StyleGrid(_ticketGrid);
        _ticketGrid.DataSource = _tickets;
        UiHelper.AddTextColumn(_ticketGrid, nameof(RestockTicket.Id), "Phiếu", 8);
        UiHelper.AddTextColumn(_ticketGrid, nameof(RestockTicket.MachineText), "Máy", 10);
        UiHelper.AddTextColumn(_ticketGrid, nameof(RestockTicket.StaffText), "Nhân viên", 16);
        UiHelper.AddTextColumn(_ticketGrid, nameof(RestockTicket.TrayTotal), "Số khay", 8, alignRight: true);
        UiHelper.AddTextColumn(_ticketGrid, nameof(RestockTicket.StatusText), "Trạng thái", 12);
        UiHelper.AddTextColumn(_ticketGrid, nameof(RestockTicket.Note), "Ghi chú", 20);
        UiHelper.AddTextColumn(_ticketGrid, nameof(RestockTicket.CreatedText), "Tạo lúc", 14);
        UiHelper.AddTextColumn(_ticketGrid, nameof(RestockTicket.CompletedText), "Hoàn tất lúc", 14);

        btnRefresh.Click += async (_, _) => await UiHelper.RunAsync(this, LoadAsync);
        btnDetail.Click += async (_, _) => await UiHelper.RunAsync(this, ShowDetailAsync);
        btnStart.Click += async (_, _) => await UiHelper.RunAsync(this, StartTicketAsync);
        btnConfirm.Click += async (_, _) => await UiHelper.RunAsync(this, ConfirmTicketAsync);
        btnCancel.Click += async (_, _) => await UiHelper.RunAsync(this, CancelTicketAsync);
        _ticketGrid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await UiHelper.RunAsync(this, ShowDetailAsync); };

        var panel = new Panel { Dock = DockStyle.Fill };
        panel.Controls.Add(_ticketGrid);
        panel.Controls.Add(bar);
        return panel;
    }

    private RestockTicket? SelectedTicket => _tickets.Current as RestockTicket;

    public override async Task LoadAsync()
    {
        if (_isAdmin) await LoadSuggestionsAsync();
        await LoadTicketsAsync();
    }

    private async Task LoadSuggestionsAsync()
    {
        var list = await _api.GetRestockSuggestionsAsync();
        if (IsDisposed) return;
        _suggestions.DataSource = new BindingList<RestockSuggestion>(list);
    }

    private async Task LoadTicketsAsync()
    {
        var status = ((ComboItem<string?>)_cboStatus.SelectedItem!).Value;
        var keepId = SelectedTicket?.Id;
        var list = await _api.GetRestockTicketsAsync(status);
        if (IsDisposed) return;

        _tickets.DataSource = new BindingList<RestockTicket>(list);
        if (keepId.HasValue)
        {
            var index = list.FindIndex(t => t.Id == keepId.Value);
            if (index >= 0) _tickets.Position = index;
        }
    }

    // ----- Admin: tạo phiếu -----
    private async Task CreateTicketAsync()
    {
        if (_suggestions.Current is not RestockSuggestion suggestion)
        {
            Info("Hãy chọn một máy cần tiếp hàng.");
            return;
        }
        var staff = await _api.GetStaffAsync();
        using var form = new CreateTicketForm(_api, suggestion, staff);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) await LoadAsync();
    }

    // ----- Xem chi tiết / nhận / xác nhận / hủy -----
    private async Task ShowDetailAsync()
    {
        if (SelectedTicket is not { } ticket) { Info("Hãy chọn một phiếu."); return; }
        var full = await _api.GetRestockTicketAsync(ticket.Id);
        using var form = new TicketDetailForm(_api, full, confirmMode: false);
        form.ShowDialog(FindForm());
    }

    private async Task StartTicketAsync()
    {
        if (SelectedTicket is not { } ticket) { Info("Hãy chọn một phiếu."); return; }
        if (ticket.Status != TicketStatus.Open)
        {
            Info("Chỉ nhận được phiếu đang ở trạng thái \"Chờ nhận\".");
            return;
        }
        await _api.StartRestockTicketAsync(ticket.Id);
        await LoadTicketsAsync();
    }

    private async Task ConfirmTicketAsync()
    {
        if (SelectedTicket is not { } ticket) { Info("Hãy chọn một phiếu."); return; }
        if (ticket.IsFinished)
        {
            Info("Phiếu này đã hoàn tất hoặc đã hủy, không xác nhận được nữa.");
            return;
        }
        var full = await _api.GetRestockTicketAsync(ticket.Id); // cần danh sách khay đầy đủ
        using var form = new TicketDetailForm(_api, full, confirmMode: true);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) await LoadAsync(); // tồn kho và cảnh báo đã đổi
    }

    private async Task CancelTicketAsync()
    {
        if (SelectedTicket is not { } ticket) { Info("Hãy chọn một phiếu."); return; }
        if (ticket.IsFinished)
        {
            Info("Phiếu này đã hoàn tất hoặc đã hủy rồi.");
            return;
        }
        var ask = MessageBox.Show(FindForm(), $"Hủy phiếu #{ticket.Id} của máy {ticket.MachineText}?", "Xác nhận",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (ask != DialogResult.Yes) return;

        await _api.CancelRestockTicketAsync(ticket.Id);
        await LoadTicketsAsync();
    }

    private void Info(string message)
        => MessageBox.Show(FindForm(), message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
