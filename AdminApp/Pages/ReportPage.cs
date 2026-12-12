using System.ComponentModel;
using AdminApp.Api;
using AdminApp.Controls;
using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Pages;

/// <summary>
/// UC04 - Báo cáo doanh thu (chỉ Admin). Chọn khoảng ngày (mặc định 7 ngày gần nhất, tối đa 366 ngày)
/// và cách nhóm (ngày / máy / sản phẩm). Doanh thu chỉ tính đơn COMPLETED; đơn REFUNDED không tính.
/// </summary>
public sealed class ReportPage : PageBase
{
    private readonly IApiClient _api;
    private readonly DateTimePicker _dtFrom = new() { Format = DateTimePickerFormat.Short, Width = 130 };
    private readonly DateTimePicker _dtTo = new() { Format = DateTimePickerFormat.Short, Width = 130 };
    private readonly ComboBox _cboGroup = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly Label _lblRevenue = new() { AutoSize = true, Font = new Font("Segoe UI", 11F, FontStyle.Bold), Padding = new Padding(0, 0, 28, 0) };
    private readonly Label _lblOrders = new() { AutoSize = true, Font = new Font("Segoe UI", 11F, FontStyle.Bold), Padding = new Padding(0, 0, 28, 0) };
    private readonly Label _lblRefund = new() { AutoSize = true, Font = new Font("Segoe UI", 11F, FontStyle.Bold) };
    private readonly DataGridView _grid = new();
    private readonly BindingSource _binding = new();
    private readonly BarChartPanel _chart = new() { Dock = DockStyle.Fill };

    public ReportPage(IApiClient api)
    {
        _api = api;

        _dtTo.Value = DateTime.Today;
        _dtFrom.Value = DateTime.Today.AddDays(-6);

        _cboGroup.Items.Add(new ComboItem<string>("day", "Theo ngày"));
        _cboGroup.Items.Add(new ComboItem<string>("machine", "Theo máy"));
        _cboGroup.Items.Add(new ComboItem<string>("product", "Theo sản phẩm"));
        _cboGroup.SelectedIndex = 0;

        var btnView = new Button { Text = "Xem báo cáo", AutoSize = true };
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        toolbar.Controls.Add(new Label { Text = "Từ ngày:", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
        toolbar.Controls.Add(_dtFrom);
        toolbar.Controls.Add(new Label { Text = "Đến ngày:", AutoSize = true, Padding = new Padding(8, 7, 0, 0) });
        toolbar.Controls.Add(_dtTo);
        toolbar.Controls.Add(new Label { Text = "Nhóm:", AutoSize = true, Padding = new Padding(8, 7, 0, 0) });
        toolbar.Controls.Add(_cboGroup);
        toolbar.Controls.Add(btnView);

        var summary = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10, 8, 6, 8), BackColor = Color.FromArgb(240, 246, 255) };
        summary.Controls.AddRange(new Control[] { _lblRevenue, _lblOrders, _lblRefund });

        UiHelper.StyleGrid(_grid);
        _grid.DataSource = _binding;
        UiHelper.AddTextColumn(_grid, nameof(RevenueRow.Key), "Ngày", 40);
        UiHelper.AddTextColumn(_grid, nameof(RevenueRow.Orders), "Số đơn", 20, alignRight: true);
        UiHelper.AddTextColumn(_grid, nameof(RevenueRow.Revenue), "Doanh thu (VNĐ)", 40, "N0", alignRight: true);

        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(_chart);

        // Thêm Fill trước, rồi summary, rồi toolbar (Top thêm sau nằm trên cùng).
        Controls.Add(split);
        Controls.Add(summary);
        Controls.Add(toolbar);

        Load += (_, _) =>
        {
            if (Width > 400) split.SplitterDistance = Width * 2 / 5;
        };

        btnView.Click += async (_, _) => await UiHelper.RunAsync(this, ReloadAsync);
        ShowTotals(0, 0, 0);
    }

    public override Task LoadAsync() => ReloadAsync();

    private async Task ReloadAsync()
    {
        var from = _dtFrom.Value.Date;
        var to = _dtTo.Value.Date;
        if (from > to)
        {
            MessageBox.Show(FindForm(), "\"Từ ngày\" phải trước hoặc bằng \"Đến ngày\".", "Khoảng ngày không hợp lệ",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if ((to - from).TotalDays >= 366)
        {
            MessageBox.Show(FindForm(), "Chỉ xem được tối đa 366 ngày mỗi lần.", "Khoảng ngày quá dài",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var group = ((ComboItem<string>)_cboGroup.SelectedItem!).Value;
        var report = await _api.GetRevenueReportAsync(from, to, group);
        if (IsDisposed) return;

        _grid.Columns[0].HeaderText = group switch { "machine" => "Máy", "product" => "Sản phẩm", _ => "Ngày" };
        _binding.DataSource = new BindingList<RevenueRow>(report.Rows);
        _chart.SetData(report.Rows.Select(r => (r.Key, r.Revenue)).ToList());
        ShowTotals(report.TotalRevenue, report.TotalOrders, report.RefundedAmount);
    }

    private void ShowTotals(long revenue, int orders, long refunded)
    {
        _lblRevenue.Text = "Tổng doanh thu: " + Labels.MoneyText(revenue);
        _lblOrders.Text = "Tổng số đơn: " + orders;
        _lblRefund.Text = "Đã hoàn tiền: " + Labels.MoneyText(refunded);
    }
}
