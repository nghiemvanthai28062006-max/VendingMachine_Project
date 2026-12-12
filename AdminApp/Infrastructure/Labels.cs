namespace AdminApp.Infrastructure;

/// <summary>Đổi mã trạng thái/loại (chuỗi tiếng Anh) sang nhãn tiếng Việt để hiển thị.</summary>
public static class Labels
{
    public static string AlertTypeText(string type) => type switch
    {
        AlertTypes.LowStock => "Sắp hết hàng",
        AlertTypes.OutOfStock => "Hết hàng",
        AlertTypes.Jammed => "Kẹt hàng",
        AlertTypes.MachineOffline => "Máy mất kết nối",
        _ => type
    };

    public static string MachineStatusText(string status) => status switch
    {
        MachineStatus.Active => "Hoạt động",
        MachineStatus.Maintenance => "Bảo trì",
        _ => status
    };

    public static string ConnectionText(string connection) => connection switch
    {
        ConnectionState.Online => "Trực tuyến",
        ConnectionState.Offline => "Ngoại tuyến",
        _ => connection
    };

    public static string TicketStatusText(string status) => status switch
    {
        TicketStatus.Open => "Chờ nhận",
        TicketStatus.InProgress => "Đang châm",
        TicketStatus.Done => "Hoàn tất",
        TicketStatus.Cancelled => "Đã hủy",
        _ => status
    };

    public static string OrderStatusText(string status) => status switch
    {
        OrderStatus.PendingPayment => "Chờ thanh toán",
        OrderStatus.Paid => "Đã thanh toán",
        OrderStatus.Dispensing => "Đang nhả hàng",
        OrderStatus.Completed => "Hoàn tất",
        OrderStatus.Expired => "Hết hạn",
        OrderStatus.PaymentFailed => "Thanh toán lỗi",
        OrderStatus.DispenseFailed => "Nhả hàng lỗi",
        OrderStatus.Refunded => "Đã hoàn tiền",
        _ => status
    };

    public static string PaymentStatusText(string status) => status switch
    {
        "PENDING" => "Chờ thanh toán",
        "SUCCESS" => "Thành công",
        "FAILED" => "Thất bại",
        _ => status
    };

    public static string RefundReasonText(string reason) => reason switch
    {
        "JAMMED" => "Kẹt hàng",
        "DISPENSE_TIMEOUT" => "Quá 30 giây không có kết quả nhả hàng",
        "DEVICE_NO_ACK" => "Quá 60 giây máy chưa xác nhận nhả hàng",
        _ => reason
    };

    public static string MoneyText(long amount) => amount.ToString("N0") + " VNĐ";

    public static string DateTimeText(DateTimeOffset? value, string format = "dd/MM/yyyy HH:mm")
        => value?.ToString(format) ?? "-";
}
