using System.Text.Json.Serialization;
using AdminApp.Infrastructure;

namespace AdminApp.Models;

// API.md B7. App chỉ ĐỌC đơn hàng.

public class OrderPayment
{
    public string Status { get; set; } = "";
    public string? Method { get; set; }
    public string? TransactionCode { get; set; }
}

public class OrderRefund
{
    public string Status { get; set; } = "";
    public int Amount { get; set; }
    public string? Reason { get; set; }
}

public class Order
{
    public int Id { get; set; }
    public int? MachineId { get; set; }          // chỉ để lọc ở bản giả lập; Server có thể không gửi
    public string MachineCode { get; set; } = "";
    public string TrayCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public int Amount { get; set; }
    public string Status { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public OrderPayment? Payment { get; set; }
    public OrderRefund? Refund { get; set; }

    [JsonIgnore] public string StatusText => Labels.OrderStatusText(Status);
    [JsonIgnore] public string CreatedText => Labels.DateTimeText(CreatedAt, "dd/MM/yyyy HH:mm:ss");
}
