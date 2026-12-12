namespace AdminApp.Infrastructure;

// File 1, mục 8: trạng thái/loại khai báo hằng, không gõ chuỗi trực tiếp ở nhiều nơi.

public static class Roles
{
    public const string Admin = "ADMIN";
    public const string Staff = "STAFF";
}

public static class MachineStatus
{
    public const string Active = "ACTIVE";
    public const string Maintenance = "MAINTENANCE";
}

public static class ConnectionState
{
    public const string Online = "ONLINE";
    public const string Offline = "OFFLINE";
}

public static class AlertTypes
{
    public const string LowStock = "LOW_STOCK";
    public const string OutOfStock = "OUT_OF_STOCK";
    public const string Jammed = "JAMMED";
    public const string MachineOffline = "MACHINE_OFFLINE";
}

public static class TicketStatus
{
    public const string Open = "OPEN";
    public const string InProgress = "IN_PROGRESS";
    public const string Done = "DONE";
    public const string Cancelled = "CANCELLED";
}

public static class OrderStatus
{
    public const string PendingPayment = "PENDING_PAYMENT";
    public const string Paid = "PAID";
    public const string Dispensing = "DISPENSING";
    public const string Completed = "COMPLETED";
    public const string Expired = "EXPIRED";
    public const string PaymentFailed = "PAYMENT_FAILED";
    public const string DispenseFailed = "DISPENSE_FAILED";
    public const string Refunded = "REFUNDED";

    public static readonly string[] All =
    {
        PendingPayment, Paid, Dispensing, Completed, Expired, PaymentFailed, DispenseFailed, Refunded
    };
}

public static class ErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string DuplicateCode = "DUPLICATE_CODE";
    public const string NetworkError = "NETWORK_ERROR";
}
