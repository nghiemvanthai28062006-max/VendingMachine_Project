using System.ComponentModel;
using AdminApp.Api;
using AdminApp.Forms;
using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Pages;

/// <summary>
/// UC02 - Quản lý máy và khay (chỉ Admin). Nửa trên: danh sách máy (kèm ONLINE/OFFLINE).
/// Nửa dưới: các khay của máy đang chọn. Chọn máy khác thì khay tự tải lại.
/// </summary>
public sealed class MachinesPage : PageBase
{
    private readonly IApiClient _api;
    private readonly DataGridView _machineGrid = new();
    private readonly DataGridView _trayGrid = new();
    private readonly BindingSource _machines = new();
    private readonly BindingSource _trays = new();
    private readonly SplitContainer _split = new() { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
    private readonly Label _lblTrays = new()
    {
        AutoSize = true,
        Padding = new Padding(0, 7, 14, 0),
        Font = new Font("Segoe UI", 10F, FontStyle.Bold),
        Text = "Khay:"
    };

    private int _trayLoadVersion;      // chống kết quả cũ ghi đè kết quả mới khi đổi máy nhanh
    private bool _suppressSelection;   // tắt tải khay khi đang nạp lại danh sách máy

    public MachinesPage(IApiClient api)
    {
        _api = api;

        // ----- Nửa trên: máy -----
        var btnRefresh = new Button { Text = "Làm mới", AutoSize = true };
        var btnAddMachine = new Button { Text = "Thêm máy", AutoSize = true };
        var btnEditMachine = new Button { Text = "Sửa máy", AutoSize = true };
        var machineBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        machineBar.Controls.AddRange(new Control[] { btnRefresh, btnAddMachine, btnEditMachine });

        UiHelper.StyleGrid(_machineGrid);
        _machineGrid.DataSource = _machines;
        UiHelper.AddTextColumn(_machineGrid, nameof(Machine.Code), "Mã máy", 10);
        UiHelper.AddTextColumn(_machineGrid, nameof(Machine.Name), "Tên máy", 25);
        UiHelper.AddTextColumn(_machineGrid, nameof(Machine.Location), "Vị trí", 25);
        UiHelper.AddTextColumn(_machineGrid, nameof(Machine.StatusText), "Trạng thái", 12);
        UiHelper.AddTextColumn(_machineGrid, nameof(Machine.ConnectionText), "Kết nối", 12);
        UiHelper.AddTextColumn(_machineGrid, nameof(Machine.LastHeartbeatText), "Tín hiệu cuối", 18);

        _split.Panel1.Controls.Add(_machineGrid);
        _split.Panel1.Controls.Add(machineBar);

        // ----- Nửa dưới: khay -----
        var btnAddTray = new Button { Text = "Thêm khay", AutoSize = true };
        var btnEditTray = new Button { Text = "Sửa khay", AutoSize = true };
        var trayBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        trayBar.Controls.AddRange(new Control[] { _lblTrays, btnAddTray, btnEditTray });

        UiHelper.StyleGrid(_trayGrid);
        _trayGrid.DataSource = _trays;
        UiHelper.AddTextColumn(_trayGrid, nameof(Tray.Code), "Mã khay", 12);
        UiHelper.AddTextColumn(_trayGrid, nameof(Tray.ProductText), "Sản phẩm", 34);
        UiHelper.AddTextColumn(_trayGrid, nameof(Tray.Quantity), "Số chai", 14, alignRight: true);
        UiHelper.AddTextColumn(_trayGrid, nameof(Tray.Capacity), "Sức chứa", 14, alignRight: true);
        UiHelper.AddTextColumn(_trayGrid, nameof(Tray.LowStockThreshold), "Ngưỡng sắp hết", 16, alignRight: true);

        _split.Panel2.Controls.Add(_trayGrid);
        _split.Panel2.Controls.Add(trayBar);

        Controls.Add(_split);

        // Đặt vị trí thanh chia sau khi form có kích thước thật.
        Load += (_, _) =>
        {
            if (Height > 250) _split.SplitterDistance = Height / 2;
        };

        btnRefresh.Click += async (_, _) => await UiHelper.RunAsync(this, LoadAsync);
        btnAddMachine.Click += async (_, _) => await UiHelper.RunAsync(this, AddMachineAsync);
        btnEditMachine.Click += async (_, _) => await UiHelper.RunAsync(this, EditMachineAsync);
        btnAddTray.Click += async (_, _) => await UiHelper.RunAsync(this, AddTrayAsync);
        btnEditTray.Click += async (_, _) => await UiHelper.RunAsync(this, EditTrayAsync);
        _machineGrid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await UiHelper.RunAsync(this, EditMachineAsync); };
        _trayGrid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await UiHelper.RunAsync(this, EditTrayAsync); };
        _machines.CurrentChanged += async (_, _) =>
        {
            if (_suppressSelection) return;
            await UiHelper.RunAsync(this, LoadTraysAsync);
        };
    }

    private Machine? SelectedMachine => _machines.Current as Machine;
    private Tray? SelectedTray => _trays.Current as Tray;

    public override async Task LoadAsync()
    {
        var keepId = SelectedMachine?.Id;
        var list = await _api.GetMachinesAsync();
        if (IsDisposed) return;

        _suppressSelection = true;
        try
        {
            _machines.DataSource = new BindingList<Machine>(list);
            if (keepId.HasValue)
            {
                var index = list.FindIndex(m => m.Id == keepId.Value);
                if (index >= 0) _machines.Position = index;
            }
        }
        finally
        {
            _suppressSelection = false;
        }

        await LoadTraysAsync();
    }

    private async Task LoadTraysAsync()
    {
        var machine = SelectedMachine;
        var version = ++_trayLoadVersion;

        if (machine is null)
        {
            _trays.DataSource = new BindingList<Tray>();
            _lblTrays.Text = "Khay: (chưa chọn máy)";
            return;
        }

        _lblTrays.Text = $"Khay của máy {machine.Code}:";
        var list = await _api.GetTraysAsync(machine.Id);
        if (version != _trayLoadVersion || IsDisposed) return; // đã đổi máy trong lúc chờ

        var keepId = SelectedTray?.Id;
        _trays.DataSource = new BindingList<Tray>(list);
        if (keepId.HasValue)
        {
            var index = list.FindIndex(t => t.Id == keepId.Value);
            if (index >= 0) _trays.Position = index;
        }
    }

    private async Task AddMachineAsync()
    {
        using var form = new MachineEditForm(_api, null);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) await LoadAsync();
    }

    private async Task EditMachineAsync()
    {
        if (SelectedMachine is not { } machine)
        {
            Info("Hãy chọn một máy.");
            return;
        }
        using var form = new MachineEditForm(_api, machine);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) await LoadAsync();
    }

    private async Task AddTrayAsync()
    {
        if (SelectedMachine is not { } machine)
        {
            Info("Hãy chọn máy trước khi thêm khay.");
            return;
        }
        var products = await _api.GetProductsAsync();
        using var form = new TrayEditForm(_api, machine.Id, null, products);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) await LoadTraysAsync();
    }

    private async Task EditTrayAsync()
    {
        if (SelectedMachine is not { } machine || SelectedTray is not { } tray)
        {
            Info("Hãy chọn một khay.");
            return;
        }
        var products = await _api.GetProductsAsync();
        using var form = new TrayEditForm(_api, machine.Id, tray, products);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) await LoadTraysAsync();
    }

    private void Info(string message)
        => MessageBox.Show(FindForm(), message, "Chưa chọn", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
