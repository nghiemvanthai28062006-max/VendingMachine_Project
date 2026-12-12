using AdminApp.Api;
using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Forms;

/// <summary>
/// Hộp thoại thêm/sửa máy (UC02). Thêm: nhập mã, tên, vị trí (máy mới luôn ACTIVE).
/// Sửa: không đổi được mã; sửa tên, vị trí, trạng thái (Hoạt động / Bảo trì).
/// </summary>
public sealed class MachineEditForm : Form
{
    private readonly IApiClient _api;
    private readonly Machine? _existing;

    private readonly TextBox _txtCode = new() { Dock = DockStyle.Fill, MaxLength = 20 };
    private readonly TextBox _txtName = new() { Dock = DockStyle.Fill, MaxLength = 100 };
    private readonly TextBox _txtLocation = new() { Dock = DockStyle.Fill, MaxLength = 200 };
    private readonly ComboBox _cboStatus = new() { Dock = DockStyle.Left, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label _lblError = new() { Dock = DockStyle.Fill, ForeColor = Color.Firebrick };
    private readonly Button _btnSave = new() { Text = "Lưu", Width = 110, Height = 34 };
    private readonly Button _btnCancel = new() { Text = "Hủy", Width = 110, Height = 34, DialogResult = DialogResult.Cancel };
    private readonly ErrorProvider _errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
    private readonly Dictionary<string, Control> _fieldMap;

    public MachineEditForm(IApiClient api, Machine? existing)
    {
        _api = api;
        _existing = existing;
        var isEdit = existing != null;

        Text = isEdit ? "Sửa máy" : "Thêm máy";
        ClientSize = new Size(460, isEdit ? 290 : 240);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 10F);
        AcceptButton = _btnSave;
        CancelButton = _btnCancel;

        _cboStatus.Items.Add(new ComboItem<string>(MachineStatus.Active, "Hoạt động"));
        _cboStatus.Items.Add(new ComboItem<string>(MachineStatus.Maintenance, "Bảo trì"));
        _cboStatus.SelectedIndex = 0;

        _fieldMap = new Dictionary<string, Control>
        {
            ["code"] = _txtCode,
            ["name"] = _txtName,
            ["location"] = _txtLocation,
            ["status"] = _cboStatus
        };

        if (existing != null)
        {
            _txtCode.Text = existing.Code;
            _txtCode.ReadOnly = true; // không đổi được mã máy (API.md B4)
            _txtName.Text = existing.Name;
            _txtLocation.Text = existing.Location ?? "";
            for (var i = 0; i < _cboStatus.Items.Count; i++)
                if (((ComboItem<string>)_cboStatus.Items[i]!).Value == existing.Status) _cboStatus.SelectedIndex = i;
        }

        var inputRows = isEdit ? 4 : 3;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = inputRows + 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < inputRows; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        UiHelper.AddRow(layout, 0, "Mã máy", _txtCode);
        UiHelper.AddRow(layout, 1, "Tên máy", _txtName);
        UiHelper.AddRow(layout, 2, "Vị trí", _txtLocation);
        if (isEdit) UiHelper.AddRow(layout, 3, "Trạng thái", _cboStatus);

        layout.Controls.Add(_lblError, 0, inputRows);
        layout.SetColumnSpan(_lblError, 2);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        buttons.Controls.Add(_btnCancel);
        buttons.Controls.Add(_btnSave);
        layout.Controls.Add(buttons, 0, inputRows + 1);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        _btnSave.Click += OnSaveClick;
    }

    private async void OnSaveClick(object? sender, EventArgs e)
    {
        UiHelper.ClearFieldErrors(_errors, _fieldMap.Values);
        _lblError.Text = "";

        var location = string.IsNullOrWhiteSpace(_txtLocation.Text) ? null : _txtLocation.Text.Trim();

        _btnSave.Enabled = false;
        try
        {
            if (_existing == null)
            {
                await _api.CreateMachineAsync(new MachineCreateRequest
                {
                    Code = _txtCode.Text.Trim(),
                    Name = _txtName.Text.Trim(),
                    Location = location
                });
            }
            else
            {
                var status = ((ComboItem<string>)_cboStatus.SelectedItem!).Value;
                await _api.UpdateMachineAsync(_existing.Id, new MachineUpdateRequest
                {
                    Name = _txtName.Text.Trim(),
                    Location = location,
                    Status = status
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
