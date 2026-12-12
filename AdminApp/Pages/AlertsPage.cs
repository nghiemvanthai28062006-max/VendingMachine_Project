using System.ComponentModel;
using AdminApp.Api;
using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Pages;

/// <summary>
/// UC07 - Xem và xử lý cảnh báo (Admin và Nhân viên). Lọc theo trạng thái / loại / máy,
/// tự làm mới mỗi 10 giây, nút "Đánh dấu đã xử lý" (BR-21).
/// Cảnh báo ảo MACHINE_OFFLINE (Virtual) do Server tính lúc đọc nên không đóng được.
/// </summary>
public sealed class AlertsPage : PageBase
{
    private readonly IApiClient _api;
    private readonly DataGridView _grid = new();
    private readonly BindingSource _binding = new();
    private readonly ComboBox _cboState = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly ComboBox _cboType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly ComboBox _cboMachine = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly Label _lblStatus = new() { AutoSize = true, ForeColor = Color.Gray, Padding = new Padding(10, 7, 0, 0) };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 10_000 };

    private bool _loading;       // đang gọi Server
    private bool _reloadAgain;   // có yêu cầu tải lại trong lúc đang tải
    private bool _suppress;      // tắt sự kiện đổi bộ lọc khi đang nạp danh sách máy

    public AlertsPage(IApiClient api)
    {
        _api = api;

        // Bộ lọc
        _cboState.Items.Add(new ComboItem<bool?>(false, "Chưa xử lý"));
        _cboState.Items.Add(new ComboItem<bool?>(true, "Đã xử lý"));
        _cboState.Items.Add(new ComboItem<bool?>(null, "Tất cả"));
        _cboState.SelectedIndex = 0;

        _cboType.Items.Add(new ComboItem<string?>(null, "Tất cả loại"));
        foreach (var type in new[] { AlertTypes.LowStock, AlertTypes.OutOfStock, AlertTypes.Jammed, AlertTypes.MachineOffline })
            _cboType.Items.Add(new ComboItem<string?>(type, Labels.AlertTypeText(type)));
        _cboType.SelectedIndex = 0;

        _cboMachine.Items.Add(new ComboItem<int?>(null, "Tất cả máy"));
        _cboMachine.SelectedIndex = 0;

        var btnRefresh = new Button { Text = "Làm mới", AutoSize = true };
        var btnResolve = new Button { Text = "Đánh dấu đã xử lý", AutoSize = true };

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        toolbar.Controls.Add(new Label { Text = "Trạng thái:", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
        toolbar.Controls.Add(_cboState);
        toolbar.Controls.Add(new Label { Text = "Loại:", AutoSize = true, Padding = new Padding(8, 7, 0, 0) });
        toolbar.Controls.Add(_cboType);
        toolbar.Controls.Add(new Label { Text = "Máy:", AutoSize = true, Padding = new Padding(8, 7, 0, 0) });
        toolbar.Controls.Add(_cboMachine);
        toolbar.Controls.Add(btnRefresh);
        toolbar.Controls.Add(btnResolve);
        toolbar.Controls.Add(_lblStatus);

        // Lưới
        UiHelper.StyleGrid(_grid);
        _grid.DataSource = _binding;
        UiHelper.AddTextColumn(_grid, nameof(Alert.TypeText), "Loại", 14);
        UiHelper.AddTextColumn(_grid, nameof(Alert.Message), "Nội dung", 44);
        UiHelper.AddTextColumn(_grid, nameof(Alert.StateText), "Trạng thái", 12);
        UiHelper.AddTextColumn(_grid, nameof(Alert.CreatedText), "Phát sinh lúc", 15);
        UiHelper.AddTextColumn(_grid, nameof(Alert.ResolvedText), "Xử lý lúc", 15);
        _grid.DataBindingComplete += (_, _) => ColorRows();

        // Thêm control Fill trước, Top sau.
        Controls.Add(_grid);
        Controls.Add(toolbar);

        // Sự kiện
        btnRefresh.Click += async (_, _) => await UiHelper.RunAsync(this, ReloadAsync);
        btnResolve.Click += async (_, _) => await UiHelper.RunAsync(this, ResolveAsync);
        EventHandler onFilterChanged = async (_, _) =>
        {
            if (_suppress) return;
            await UiHelper.RunAsync(this, ReloadAsync);
        };
        _cboState.SelectedIndexChanged += onFilterChanged;
        _cboType.SelectedIndexChanged += onFilterChanged;
        _cboMachine.SelectedIndexChanged += onFilterChanged;

        // Tự làm mới mỗi 10 giây (API.md/File 02 mốc M3). Lỗi mạng chỉ báo nhỏ ở nhãn, không bật hộp thoại.
        _timer.Tick += async (_, _) =>
        {
            try { await ReloadAsync(); }
            catch (Exception)
            {
                if (!IsDisposed) _lblStatus.Text = "Mất kết nối Server, đang thử lại...";
            }
        };
    }

    public override async Task LoadAsync()
    {
        await LoadMachinesAsync();
        await ReloadAsync();
        if (!IsDisposed) _timer.Start();
    }

    private async Task LoadMachinesAsync()
    {
        var machines = await _api.GetMachinesAsync();
        if (IsDisposed) return;

        _suppress = true;
        try
        {
            _cboMachine.Items.Clear();
            _cboMachine.Items.Add(new ComboItem<int?>(null, "Tất cả máy"));
            foreach (var m in machines)
                _cboMachine.Items.Add(new ComboItem<int?>(m.Id, $"{m.Code} - {m.Name}"));
            _cboMachine.SelectedIndex = 0;
        }
        finally
        {
            _suppress = false;
        }
    }

    private async Task ReloadAsync()
    {
        if (_loading)
        {
            _reloadAgain = true; // bộ lọc vừa đổi: tải lại ngay khi lượt hiện tại xong
            return;
        }

        _loading = true;
        try
        {
            do
            {
                _reloadAgain = false;

                var keepId = (_binding.Current as Alert)?.Id;
                var resolved = ((ComboItem<bool?>)_cboState.SelectedItem!).Value;
                var type = ((ComboItem<string?>)_cboType.SelectedItem!).Value;
                var machineId = ((ComboItem<int?>)_cboMachine.SelectedItem!).Value;

                var list = await _api.GetAlertsAsync(resolved, machineId, type);
                if (IsDisposed) return;

                _binding.DataSource = new BindingList<Alert>(list);
                if (keepId.HasValue)
                {
                    var index = list.FindIndex(a => a.Id == keepId.Value);
                    if (index >= 0) _binding.Position = index;
                }
                _lblStatus.Text = "Cập nhật lúc " + DateTime.Now.ToString("HH:mm:ss");
            }
            while (_reloadAgain);
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task ResolveAsync()
    {
        if (_binding.Current is not Alert alert)
        {
            Info("Hãy chọn một cảnh báo.");
            return;
        }
        if (alert.Virtual)
        {
            Info("Cảnh báo mất kết nối do hệ thống tự tính theo tín hiệu của máy, không đóng thủ công được.\n" +
                 "Khi máy kết nối lại thì cảnh báo tự biến mất.");
            return;
        }
        if (!alert.CanResolve)
        {
            Info("Cảnh báo này đã được xử lý rồi.");
            return;
        }

        var note = alert.Type == AlertTypes.Jammed
            ? "\n\nLưu ý: sau khi đóng, khay sẽ được bán lại. Chỉ đóng khi đã kiểm tra và gỡ kẹt."
            : "";
        var ask = MessageBox.Show(FindForm(), "Đánh dấu cảnh báo này là đã xử lý?\n\n" + alert.Message + note,
            "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (ask != DialogResult.Yes) return;

        try
        {
            await _api.ResolveAlertAsync(alert.Id!.Value);
        }
        catch (ApiException ex) when (ex.Code == "INVALID_STATE")
        {
            // Người khác vừa đóng rồi: báo nhẹ rồi tải lại.
            Info(ex.Message);
        }
        await ReloadAsync();
    }

    private void ColorRows()
    {
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.DataBoundItem is not Alert a) continue;
            row.DefaultCellStyle.BackColor = a.IsResolved ? SystemColors.Window : a.Type switch
            {
                AlertTypes.Jammed or AlertTypes.MachineOffline => Color.FromArgb(255, 226, 226),
                AlertTypes.OutOfStock => Color.FromArgb(255, 238, 210),
                AlertTypes.LowStock => Color.FromArgb(255, 250, 210),
                _ => SystemColors.Window
            };
            row.DefaultCellStyle.ForeColor = Color.Black;
        }
    }

    private void Info(string message)
        => MessageBox.Show(FindForm(), message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
        }
        base.Dispose(disposing);
    }
}
