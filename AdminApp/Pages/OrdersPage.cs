using System.ComponentModel;
using AdminApp.Api;
using AdminApp.Forms;
using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Pages;

/// <summary>
/// UC06 - Tra cứu đơn hàng (Admin và Nhân viên), chỉ đọc. Lọc theo khoảng ngày, trạng thái, máy; phân trang 20 đơn/trang.
/// Nhấp đúp một dòng để xem chi tiết kèm thanh toán và hoàn tiền.
/// </summary>
public sealed class OrdersPage : PageBase
{
    private const int PageSize = 20;

    private readonly IApiClient _api;
    private readonly DataGridView _grid = new();
    private readonly BindingSource _binding = new();
    private readonly DateTimePicker _dtFrom = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false, Width = 130 };
    private readonly DateTimePicker _dtTo = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false, Width = 130 };
    private readonly ComboBox _cboStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly ComboBox _cboMachine = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly Button _btnPrev = new() { Text = "◀ Trang trước", AutoSize = true, Enabled = false };
    private readonly Button _btnNext = new() { Text = "Trang sau ▶", AutoSize = true, Enabled = false };
    private readonly Label _lblPage = new() { AutoSize = true, Padding = new Padding(10, 7, 0, 0) };

    private int _page = 1;

    public OrdersPage(IApiClient api)
    {
        _api = api;

        _cboStatus.Items.Add(new ComboItem<string?>(null, "Tất cả trạng thái"));
        foreach (var s in OrderStatus.All)
            _cboStatus.Items.Add(new ComboItem<string?>(s, Labels.OrderStatusText(s)));
        _cboStatus.SelectedIndex = 0;

        _cboMachine.Items.Add(new ComboItem<int?>(null, "Tất cả máy"));
        _cboMachine.SelectedIndex = 0;

        var btnSearch = new Button { Text = "Tìm", AutoSize = true };
        var btnDetail = new Button { Text = "Xem chi tiết", AutoSize = true };

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        toolbar.Controls.Add(new Label { Text = "Từ ngày:", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
        toolbar.Controls.Add(_dtFrom);
        toolbar.Controls.Add(new Label { Text = "Đến ngày:", AutoSize = true, Padding = new Padding(8, 7, 0, 0) });
        toolbar.Controls.Add(_dtTo);
        toolbar.Controls.Add(_cboStatus);
        toolbar.Controls.Add(_cboMachine);
        toolbar.Controls.Add(btnSearch);
        toolbar.Controls.Add(btnDetail);

        var pager = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(6) };
        pager.Controls.AddRange(new Control[] { _btnPrev, _btnNext, _lblPage });

        UiHelper.StyleGrid(_grid);
        _grid.DataSource = _binding;
        UiHelper.AddTextColumn(_grid, nameof(Order.Id), "Mã đơn", 9);
        UiHelper.AddTextColumn(_grid, nameof(Order.MachineCode), "Máy", 9);
        UiHelper.AddTextColumn(_grid, nameof(Order.TrayCode), "Khay", 8);
        UiHelper.AddTextColumn(_grid, nameof(Order.ProductName), "Sản phẩm", 25);
        UiHelper.AddTextColumn(_grid, nameof(Order.Amount), "Số tiền (VNĐ)", 14, "N0", alignRight: true);
        UiHelper.AddTextColumn(_grid, nameof(Order.StatusText), "Trạng thái", 17);
        UiHelper.AddTextColumn(_grid, nameof(Order.CreatedText), "Tạo lúc", 18);

        // Thêm control Fill trước, rồi Top và Bottom.
        Controls.Add(_grid);
        Controls.Add(toolbar);
        Controls.Add(pager);

        btnSearch.Click += async (_, _) =>
        {
            _page = 1;
            await UiHelper.RunAsync(this, ReloadAsync);
        };
        btnDetail.Click += async (_, _) => await UiHelper.RunAsync(this, ShowDetailAsync);
        _grid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await UiHelper.RunAsync(this, ShowDetailAsync); };
        _btnPrev.Click += async (_, _) =>
        {
            if (_page > 1) _page--;
            await UiHelper.RunAsync(this, ReloadAsync);
        };
        _btnNext.Click += async (_, _) =>
        {
            _page++;
            await UiHelper.RunAsync(this, ReloadAsync);
        };
    }

    public override async Task LoadAsync()
    {
        var machines = await _api.GetMachinesAsync();
        if (IsDisposed) return;

        _cboMachine.Items.Clear();
        _cboMachine.Items.Add(new ComboItem<int?>(null, "Tất cả máy"));
        foreach (var m in machines)
            _cboMachine.Items.Add(new ComboItem<int?>(m.Id, $"{m.Code} - {m.Name}"));
        _cboMachine.SelectedIndex = 0;

        _page = 1;
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        DateTime? from = _dtFrom.Checked ? _dtFrom.Value.Date : null;
        DateTime? to = _dtTo.Checked ? _dtTo.Value.Date : null;
        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            MessageBox.Show(FindForm(), "\"Từ ngày\" phải trước hoặc bằng \"Đến ngày\".", "Bộ lọc không hợp lệ",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var status = ((ComboItem<string?>)_cboStatus.SelectedItem!).Value;
        var machineId = ((ComboItem<int?>)_cboMachine.SelectedItem!).Value;

        var result = await _api.GetOrdersAsync(from, to, status, machineId, _page, PageSize);
        if (IsDisposed) return;

        _binding.DataSource = new BindingList<Order>(result.Items);

        var size = result.PageSize > 0 ? result.PageSize : PageSize;
        var pages = Math.Max(1, (int)Math.Ceiling(result.Total / (double)size));
        _lblPage.Text = $"Trang {_page}/{pages}  -  tổng {result.Total} đơn";
        _btnPrev.Enabled = _page > 1;
        _btnNext.Enabled = _page < pages;
    }

    private async Task ShowDetailAsync()
    {
        if (_binding.Current is not Order order)
        {
            MessageBox.Show(FindForm(), "Hãy chọn một đơn hàng.", "Chưa chọn", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var full = await _api.GetOrderAsync(order.Id);
        using var form = new OrderDetailForm(full);
        form.ShowDialog(FindForm());
    }
}
