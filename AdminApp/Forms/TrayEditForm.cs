using AdminApp.Api;
using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Forms;

/// <summary>
/// Hộp thoại thêm/sửa khay (UC02).
/// Thêm: nhập mã khay, sản phẩm (không bắt buộc), số chai ban đầu, sức chứa 1..30, ngưỡng cảnh báo.
/// Sửa: chỉ đổi sản phẩm, sức chứa, ngưỡng; mã khay và số chai KHÔNG sửa được
/// (số chai chỉ đổi qua đơn hàng và tiếp hàng - API.md B4).
/// </summary>
public sealed class TrayEditForm : Form
{
    private readonly IApiClient _api;
    private readonly int _machineId;
    private readonly Tray? _existing;

    private readonly TextBox _txtCode = new() { Dock = DockStyle.Fill, MaxLength = 10 };
    private readonly ComboBox _cboProduct = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _numQuantity = new() { Dock = DockStyle.Left, Width = 100, Minimum = 0, Maximum = 30, Value = 0 };
    private readonly NumericUpDown _numCapacity = new() { Dock = DockStyle.Left, Width = 100, Minimum = 1, Maximum = 30, Value = 10 };
    private readonly NumericUpDown _numThreshold = new() { Dock = DockStyle.Left, Width = 100, Minimum = 0, Maximum = 30, Value = 2 };
    private readonly Label _lblError = new() { Dock = DockStyle.Fill, ForeColor = Color.Firebrick };
    private readonly Button _btnSave = new() { Text = "Lưu", Width = 110, Height = 34 };
    private readonly Button _btnCancel = new() { Text = "Hủy", Width = 110, Height = 34, DialogResult = DialogResult.Cancel };
    private readonly ErrorProvider _errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
    private readonly Dictionary<string, Control> _fieldMap;

    public TrayEditForm(IApiClient api, int machineId, Tray? existing, IReadOnlyList<Product> products)
    {
        _api = api;
        _machineId = machineId;
        _existing = existing;
        var isEdit = existing != null;

        Text = isEdit ? "Sửa khay " + existing!.Code : "Thêm khay";
        ClientSize = new Size(480, 340);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 10F);
        AcceptButton = _btnSave;
        CancelButton = _btnCancel;

        _cboProduct.Items.Add(new ComboItem<int?>(null, "(Không gán sản phẩm)"));
        foreach (var p in products)
        {
            var suffix = p.IsActive ? "" : " (ngừng bán)";
            _cboProduct.Items.Add(new ComboItem<int?>(p.Id, $"{p.Name} {p.VolumeMl}ml{suffix}"));
        }
        _cboProduct.SelectedIndex = 0;

        _fieldMap = new Dictionary<string, Control>
        {
            ["code"] = _txtCode,
            ["productId"] = _cboProduct,
            ["quantity"] = _numQuantity,
            ["capacity"] = _numCapacity,
            ["lowStockThreshold"] = _numThreshold
        };

        if (existing != null)
        {
            _txtCode.Text = existing.Code;
            _txtCode.ReadOnly = true;
            _numQuantity.Value = Math.Clamp(existing.Quantity, (int)_numQuantity.Minimum, (int)_numQuantity.Maximum);
            _numQuantity.Enabled = false; // chỉ Server đổi số chai
            _numCapacity.Value = Math.Clamp(existing.Capacity, (int)_numCapacity.Minimum, (int)_numCapacity.Maximum);
            _numThreshold.Value = Math.Clamp(existing.LowStockThreshold, (int)_numThreshold.Minimum, (int)_numThreshold.Maximum);
            for (var i = 0; i < _cboProduct.Items.Count; i++)
                if (((ComboItem<int?>)_cboProduct.Items[i]!).Value == existing.ProductId) _cboProduct.SelectedIndex = i;
        }

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 7 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 5; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        UiHelper.AddRow(layout, 0, "Mã khay", _txtCode);
        UiHelper.AddRow(layout, 1, "Sản phẩm", _cboProduct);
        UiHelper.AddRow(layout, 2, isEdit ? "Số chai hiện có" : "Số chai ban đầu", _numQuantity);
        UiHelper.AddRow(layout, 3, "Sức chứa (1-30)", _numCapacity);
        UiHelper.AddRow(layout, 4, "Ngưỡng sắp hết", _numThreshold);

        layout.Controls.Add(_lblError, 0, 5);
        layout.SetColumnSpan(_lblError, 2);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        buttons.Controls.Add(_btnCancel);
        buttons.Controls.Add(_btnSave);
        layout.Controls.Add(buttons, 0, 6);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        _btnSave.Click += OnSaveClick;
    }

    private async void OnSaveClick(object? sender, EventArgs e)
    {
        UiHelper.ClearFieldErrors(_errors, _fieldMap.Values);
        _lblError.Text = "";

        var productId = ((ComboItem<int?>)_cboProduct.SelectedItem!).Value;

        _btnSave.Enabled = false;
        try
        {
            if (_existing == null)
            {
                await _api.CreateTrayAsync(_machineId, new TrayCreateRequest
                {
                    Code = _txtCode.Text.Trim(),
                    ProductId = productId,
                    Quantity = (int)_numQuantity.Value,
                    Capacity = (int)_numCapacity.Value,
                    LowStockThreshold = (int)_numThreshold.Value
                });
            }
            else
            {
                await _api.UpdateTrayAsync(_existing.Id, new TrayUpdateRequest
                {
                    ProductId = productId,
                    Capacity = (int)_numCapacity.Value,
                    LowStockThreshold = (int)_numThreshold.Value
                });
            }
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            UiHelper.ShowSaveError(ex, _errors, _fieldMap, _lblError);
        }
        finally
        {
            _btnSave.Enabled = true;
        }
    }
}
