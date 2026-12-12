using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Forms;

/// <summary>Chi tiết một đơn hàng kèm thanh toán và hoàn tiền (chỉ xem - App không sửa đơn).</summary>
public sealed class OrderDetailForm : Form
{
    public OrderDetailForm(Order order)
    {
        Text = "Chi tiết đơn #" + order.Id;
        ClientSize = new Size(520, 430);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 10F);

        var lines = new List<string>
        {
            $"Đơn #{order.Id}",
            $"Máy: {order.MachineCode}    Khay: {order.TrayCode}",
            $"Sản phẩm: {order.ProductName}",
            $"Số tiền: {Labels.MoneyText(order.Amount)}",
            $"Trạng thái: {order.StatusText}",
            "",
            $"Tạo lúc: {Labels.DateTimeText(order.CreatedAt, "dd/MM/yyyy HH:mm:ss")}",
            $"Thanh toán lúc: {Labels.DateTimeText(order.PaidAt, "dd/MM/yyyy HH:mm:ss")}",
            $"Hoàn tất lúc: {Labels.DateTimeText(order.CompletedAt, "dd/MM/yyyy HH:mm:ss")}",
            "",
            "--- Thanh toán ---"
        };

        if (order.Payment is { } p)
        {
            lines.Add($"Trạng thái: {Labels.PaymentStatusText(p.Status)}");
            lines.Add($"Phương thức: {p.Method ?? "-"}");
            lines.Add($"Mã giao dịch: {p.TransactionCode ?? "-"}");
        }
        else
        {
            lines.Add("(không có)");
        }

        lines.Add("");
        lines.Add("--- Hoàn tiền ---");
        if (order.Refund is { } r)
        {
            lines.Add($"Trạng thái: {(r.Status == "COMPLETED" ? "Đã hoàn" : "Đang xử lý")}");
            lines.Add($"Số tiền hoàn: {Labels.MoneyText(r.Amount)}");
            lines.Add($"Lý do: {(r.Reason == null ? "-" : Labels.RefundReasonText(r.Reason))}");
        }
        else
        {
            lines.Add("(không có)");
        }

        var text = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            BackColor = SystemColors.Control,
            TabStop = false,
            Text = string.Join(Environment.NewLine, lines)
        };

        var btnClose = new Button { Text = "Đóng", Width = 110, Height = 34, DialogResult = DialogResult.OK };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        buttons.Controls.Add(btnClose);

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };
        body.Controls.Add(text);

        // Fill thêm trước, Bottom thêm sau.
        Controls.Add(body);
        Controls.Add(buttons);
        AcceptButton = btnClose;
        CancelButton = btnClose;
    }
}
