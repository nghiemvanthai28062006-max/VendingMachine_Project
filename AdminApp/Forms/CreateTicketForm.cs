using System.ComponentModel;
using AdminApp.Api;
using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Forms;

/// <summary>
/// UC03 - Tạo phiếu tiếp hàng cho một máy (Admin). Hiện các khay sẽ vào phiếu (lấy từ gợi ý,
/// BR-13: khay có số chai nhỏ hơn hoặc bằng ngưỡng, cần châm = sức chứa trừ số chai hiện có),
/// chọn nhân viên và ghi chú.
/// </summary>
public sealed class CreateTicketForm : Form
{
    private readonly IApiClient _api;
    private readonly RestockSuggestion _suggestion;

    private readonly DataGridView _grid = new();
    private readonly ComboBox _cboStaff = new() { Dock = DockStyle.Left, Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _txtNote = new() { Dock = DockStyle.Fill, MaxLength = 255 };
    private readonly Label _lblError = new() { Dock = DockStyle.Fill, ForeColor = Color.Firebrick };
    private readonly Button _btnCreate = new() { Text = "Tạo phiếu", Width = 130, Height = 34 };
    private readonly Button _btnCancel = new() { Text = "Hủy", Width = 110, Height = 34, DialogResult = DialogResult.Cancel };
    private readonly ErrorProvider _errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
    private readonly Dictionary<string, Control> _fieldMap;

    public CreateTicketForm(IApiClient api, RestockSuggestion suggestion, IReadOnlyList<UserInfo> staff)
    {
        _api = api;
        _suggestion = suggestion;

        Text = "Tạo phiếu tiếp hàng - máy " + suggestion.MachineCode;
        ClientSize = new Size(640, 470);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 10F);
        AcceptButton = _btnCreate;
        CancelButton = _btnCancel;

        foreach (var s in staff)
            _cboStaff.Items.Add(new ComboItem<int>(s.Id, s.FullName));
        if (_cboStaff.Items.Count > 0) _cboStaff.SelectedIndex = 0;

        _fieldMap = new Dictionary<string, Control>
        {
            ["staffId"] = _cboStaff,
            ["note"] = _txtNote,
            ["machineId"] = _grid
        };

        // Lưới các khay sẽ vào phiếu (chỉ xem)
        UiHelper.StyleGrid(_grid);
        _grid.DataSource = new BindingList<SuggestionTray>(suggestion.Trays);
        UiHelper.AddTextColumn(_grid, nameof(SuggestionTray.TrayCode), "Mã khay", 14);
        UiHelper.AddTextColumn(_grid, nameof(SuggestionTray.ProductText), "Sản phẩm", 36);
        UiHelper.AddTextColumn(_grid, nameof(SuggestionTray.Quantity), "Hiện có", 16, alignRight: true);
        UiHelper.AddTextColumn(_grid, nameof(SuggestionTray.Capacity), "Sức chứa", 16, alignRight: true);
        UiHelper.AddTextColumn(_grid, nameof(SuggestionTray.PlannedQty), "Cần châm", 16, alignRight: true);

        var title = new Label
        {
            Text = $"Máy {suggestion.MachineCode}: {suggestion.Trays.Count} khay sẽ vào phiếu",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 6 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));    // tiêu đề
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));    // lưới khay
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));    // nhân viên
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));    // ghi chú
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));    // lỗi
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));    // nút

        layout.Controls.Add(title, 0, 0);
        layout.SetColumnSpan(title, 2);
        layout.Controls.Add(_grid, 0, 1);
        layout.SetColumnSpan(_grid, 2);
        UiHelper.AddRow(layout, 2, "Nhân viên", _cboStaff);
        UiHelper.AddRow(layout, 3, "Ghi chú", _txtNote);
        layout.Controls.Add(_lblError, 0, 4);
        layout.SetColumnSpan(_lblError, 2);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        buttons.Controls.Add(_btnCancel);
        buttons.Controls.Add(_btnCreate);
        layout.Controls.Add(buttons, 0, 5);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        _btnCreate.Click += OnCreateClick;
    }

    private async void OnCreateClick(object? sender, EventArgs e)
    {
        UiHelper.ClearFieldErrors(_errors, _fieldMap.Values);
        _lblError.Text = "";

        if (_cboStaff.SelectedItem is not ComboItem<int> staff)
        {
            _lblError.Text = "Chưa có nhân viên để giao phiếu.";
            return;
        }

        _btnCreate.Enabled = false;
        try
        {
            await _api.CreateRestockTicketAsync(new CreateTicketRequest
            {
                MachineId = _suggestion.MachineId,
                StaffId = staff.Value,
                Note = string.IsNullOrWhiteSpace(_txtNote.Text) ? null : _txtNote.Text.Trim()
            });
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            // NOTHING_TO_RESTOCK, STAFF_NOT_FOUND... hiện ở nhãn lỗi
            UiHelper.ShowSaveError(ex, _errors, _fieldMap, _lblError);
        }
        finally
        {
            _btnCreate.Enabled = true;
        }
    }
}
