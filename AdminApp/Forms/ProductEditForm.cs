using AdminApp.Api;
using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Forms;

/// <summary>
/// Hộp thoại thêm/sửa sản phẩm. Mẫu cho cách hiển thị VALIDATION_ERROR:
/// Server trả details[] -> tô đỏ đúng từng ô bằng ErrorProvider (File 02, mục 4).
/// </summary>
public sealed class ProductEditForm : Form
{
    private readonly IApiClient _api;
    private readonly Product? _existing;

    private readonly TextBox _txtName = new() { Dock = DockStyle.Fill, MaxLength = 100 };
    private readonly NumericUpDown _numVolume = new() { Dock = DockStyle.Left, Width = 120, Minimum = 0, Maximum = 10000, Value = 500 };
    private readonly NumericUpDown _numPrice = new() { Dock = DockStyle.Left, Width = 120, Minimum = 0, Maximum = 10_000_000, Increment = 1000, ThousandsSeparator = true };
    private readonly TextBox _txtImage = new() { Dock = DockStyle.Fill, PlaceholderText = "/images/nuoc-suoi.png" };
    private readonly Label _lblError = new() { Dock = DockStyle.Fill, ForeColor = Color.Firebrick };
    private readonly Button _btnSave = new() { Text = "Lưu", Width = 110, Height = 34 };
    private readonly Button _btnCancel = new() { Text = "Hủy", Width = 110, Height = 34, DialogResult = DialogResult.Cancel };
    private readonly ErrorProvider _errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
    private readonly Dictionary<string, Control> _fieldMap;

    public ProductEditForm(IApiClient api, Product? existing)
    {
        _api = api;
        _existing = existing;

        Text = existing == null ? "Thêm sản phẩm" : "Sửa sản phẩm";
        ClientSize = new Size(440, 270);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 10F);
        AcceptButton = _btnSave;
        CancelButton = _btnCancel;

        // Tên trường JSON (camelCase) -> ô nhập tương ứng
        _fieldMap = new Dictionary<string, Control>
        {
            ["name"] = _txtName,
            ["volumeMl"] = _numVolume,
            ["price"] = _numPrice,
            ["imageUrl"] = _txtImage
        };

        if (existing != null)
        {
            _txtName.Text = existing.Name;
            _numVolume.Value = Math.Clamp(existing.VolumeMl, (int)_numVolume.Minimum, (int)_numVolume.Maximum);
            _numPrice.Value = Math.Clamp(existing.Price, (int)_numPrice.Minimum, (int)_numPrice.Maximum);
            _txtImage.Text = existing.ImageUrl ?? "";
        }

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 6 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 4; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        AddRow(layout, 0, "Tên sản phẩm", _txtName);
        AddRow(layout, 1, "Dung tích (ml)", _numVolume);
        AddRow(layout, 2, "Giá (VNĐ)", _numPrice);
        AddRow(layout, 3, "Đường dẫn ảnh", _txtImage);
        layout.Controls.Add(_lblError, 0, 4);
        layout.SetColumnSpan(_lblError, 2);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        buttons.Controls.Add(_btnCancel);
        buttons.Controls.Add(_btnSave);
        layout.Controls.Add(buttons, 0, 5);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        _btnSave.Click += OnSaveClick;
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control input)
    {
        layout.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
        layout.Controls.Add(input, 1, row);
    }

    private async void OnSaveClick(object? sender, EventArgs e)
    {
        UiHelper.ClearFieldErrors(_errors, _fieldMap.Values);
        _lblError.Text = "";

        var request = new ProductRequest
        {
            Name = _txtName.Text.Trim(),
            VolumeMl = (int)_numVolume.Value,
            Price = (int)_numPrice.Value,
            ImageUrl = string.IsNullOrWhiteSpace(_txtImage.Text) ? null : _txtImage.Text.Trim()
        };

        _btnSave.Enabled = false;
        try
        {
            if (_existing == null) await _api.CreateProductAsync(request);
            else await _api.UpdateProductAsync(_existing.Id, request);
            DialogResult = DialogResult.OK;
        }
        catch (ApiException ex) when (ex.IsValidation)
        {
            _lblError.Text = UiHelper.ApplyFieldErrors(_errors, _fieldMap, ex);
        }
        catch (ApiException ex)
        {
            _lblError.Text = ex.Message;
        }
        catch (Exception ex)
        {
            _lblError.Text = "Có lỗi không mong muốn: " + ex.Message;
        }
        finally
        {
            _btnSave.Enabled = true;
        }
    }
}
