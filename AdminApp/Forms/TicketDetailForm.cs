using AdminApp.Api;
using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Forms;

/// <summary>
/// Chi tiết phiếu tiếp hàng. Hai chế độ:
///  - chỉ xem (confirmMode = false): hiện các khay và số chai đã châm;
///  - xác nhận (confirmMode = true, UC08): nhân viên nhập số chai THỰC châm cho từng khay (mặc định bằng số cần châm).
/// Luật BR-14: số chai hiện có cộng số châm không được vượt sức chứa; châm 0 chai thì không đóng cảnh báo.
/// </summary>
public sealed class TicketDetailForm : Form
{
    private const int ActualColumn = 5;

    private readonly IApiClient _api;
    private readonly RestockTicket _ticket;
    private readonly List<RestockItem> _items;
    private readonly bool _confirmMode;

    private readonly DataGridView _grid = new();
    private readonly Label _lblError = new() { Dock = DockStyle.Fill, ForeColor = Color.Firebrick };
    private readonly Button _btnConfirm = new() { Text = "Xác nhận đã châm", Width = 190, Height = 34 };
    private readonly Button _btnClose = new() { Height = 34, Width = 110, DialogResult = DialogResult.Cancel };

    public TicketDetailForm(IApiClient api, RestockTicket ticket, bool confirmMode)
    {
        _api = api;
        _ticket = ticket;
        _items = ticket.Items ?? new List<RestockItem>();
        _confirmMode = confirmMode;

        Text = (confirmMode ? "Xác nhận châm hàng - phiếu #" : "Chi tiết phiếu #") + ticket.Id;
        ClientSize = new Size(760, 500);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 10F);
        CancelButton = _btnClose;
        _btnClose.Text = confirmMode ? "Hủy" : "Đóng";

        var info = new Label
        {
            Dock = DockStyle.Fill,
            Text = $"Máy: {ticket.MachineText}" + (ticket.MachineName != null ? " - " + ticket.MachineName : "") +
                   $"\nNhân viên: {ticket.StaffText}      Trạng thái: {ticket.StatusText}" +
                   $"\nTạo lúc: {ticket.CreatedText}" + (string.IsNullOrWhiteSpace(ticket.Note) ? "" : $"\nGhi chú: {ticket.Note}")
        };

        BuildGrid();

        var hint = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Color.Gray,
            Text = confirmMode
                ? "Nhập số chai thực tế đã châm vào cột vàng (không vượt sức chứa). Châm 0 chai thì cảnh báo của khay đó vẫn giữ nguyên."
                : ""
        };

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 5 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        layout.Controls.Add(info, 0, 0);
        layout.Controls.Add(_grid, 0, 1);
        layout.Controls.Add(hint, 0, 2);
        layout.Controls.Add(_lblError, 0, 3);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        buttons.Controls.Add(_btnClose);
        if (confirmMode) buttons.Controls.Add(_btnConfirm);
        layout.Controls.Add(buttons, 0, 4);

        Controls.Add(layout);
        _btnConfirm.Click += OnConfirmClick;
    }

    private void BuildGrid()
    {
        UiHelper.StyleGrid(_grid);
        _grid.ReadOnly = !_confirmMode;          // chỉ cột "thực châm" được sửa (các cột khác ReadOnly riêng)
        _grid.EditMode = DataGridViewEditMode.EditOnEnter;

        void Add(string header, float weight, bool right = false, bool readOnly = true)
        {
            var col = new DataGridViewTextBoxColumn { HeaderText = header, FillWeight = weight, ReadOnly = readOnly, MinimumWidth = 70 };
            if (right) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns.Add(col);
        }
        Add("Mã khay", 12);
        Add("Sản phẩm", 30);
        Add("Hiện có", 12, right: true);
        Add("Sức chứa", 12, right: true);
        Add("Cần châm", 12, right: true);
        Add(_confirmMode ? "Thực châm (nhập)" : "Đã châm", 22, right: true, readOnly: !_confirmMode);
        if (_confirmMode) _grid.Columns[ActualColumn].DefaultCellStyle.BackColor = Color.FromArgb(255, 250, 205);

        foreach (var item in _items)
        {
            object actual = _confirmMode ? item.PlannedQty : (object)(item.ActualQty?.ToString() ?? "-");
            _grid.Rows.Add(item.TrayCode ?? ("#" + item.TrayId), item.ProductName ?? "(khay trống)",
                item.Quantity, item.Capacity, item.PlannedQty, actual);
        }
    }

    private async void OnConfirmClick(object? sender, EventArgs e)
    {
        _lblError.Text = "";
        _grid.EndEdit();

        var request = new ConfirmRestockRequest();
        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            var code = item.TrayCode ?? ("#" + item.TrayId);
            var cell = _grid.Rows[i].Cells[ActualColumn];

            if (!int.TryParse(Convert.ToString(cell.Value)?.Trim(), out var qty) || qty < 0)
            {
                _lblError.Text = $"Khay {code}: số chai thực châm phải là số nguyên từ 0 trở lên.";
                _grid.CurrentCell = cell;
                return;
            }
            var room = item.Capacity - item.Quantity;
            if (qty > room)
            {
                _lblError.Text = $"Khay {code}: chỉ châm thêm được tối đa {room} chai (sức chứa {item.Capacity}, hiện có {item.Quantity}).";
                _grid.CurrentCell = cell;
                return;
            }
            request.Items.Add(new ConfirmRestockItem { TrayId = item.TrayId, ActualQty = qty });
        }

        if (request.Items.Count == 0)
        {
            _lblError.Text = "Phiếu không có khay nào để xác nhận.";
            return;
        }

        _btnConfirm.Enabled = false;
        try
        {
            await _api.ConfirmRestockTicketAsync(_ticket.Id, request);
            DialogResult = DialogResult.OK;
        }
        catch (ApiException ex)
        {
            _lblError.Text = ex.Message; // EXCEEDS_CAPACITY, INVALID_STATE, FORBIDDEN...
        }
        catch (Exception ex)
        {
            _lblError.Text = "Có lỗi không mong muốn: " + ex.Message;
        }
        finally
        {
            _btnConfirm.Enabled = true;
        }
    }
}
