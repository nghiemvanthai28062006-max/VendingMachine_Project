using System.Text.Json.Serialization;
using AdminApp.Infrastructure;

namespace AdminApp.Models;

// API.md B6. Lưu ý: API.md mô tả JSON phiếu bằng lời (staffName, itemCount, items có quantity/capacity/actualQty).
// Mọi trường đều để "có thể vắng mặt" để chạy được dù Server đặt tên hơi khác; nếu lệch thì sửa ở file này.

public class SuggestionTray
{
    public int TrayId { get; set; }
    public string TrayCode { get; set; } = "";
    public string? ProductName { get; set; }
    public int Quantity { get; set; }
    public int Capacity { get; set; }
    public int PlannedQty { get; set; }

    [JsonIgnore] public string ProductText => ProductName ?? "(khay trống)";
}

/// <summary>Một máy cần tiếp hàng (GET /restock/suggestions), máy khẩn nhất đứng đầu.</summary>
public class RestockSuggestion
{
    public int MachineId { get; set; }
    public string MachineCode { get; set; } = "";
    public int OutOfStockTrays { get; set; }
    public int LowStockTrays { get; set; }
    public List<SuggestionTray> Trays { get; set; } = new();

    [JsonIgnore] public int NeedCount => Trays.Count;
}

public class RestockItem
{
    public int TrayId { get; set; }
    public string? TrayCode { get; set; }
    public string? ProductName { get; set; }
    public int Quantity { get; set; }       // số chai hiện có
    public int Capacity { get; set; }
    public int PlannedQty { get; set; }
    public int? ActualQty { get; set; }     // vắng mặt cho đến khi xác nhận
}

public class RestockTicket
{
    public int Id { get; set; }
    public int MachineId { get; set; }
    public string? MachineCode { get; set; }
    public string? MachineName { get; set; }
    public int? StaffId { get; set; }
    public string? StaffName { get; set; }
    public string Status { get; set; } = "";
    public string? Note { get; set; }
    public DateTimeOffset? CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int ItemCount { get; set; }
    public List<RestockItem>? Items { get; set; }   // chỉ có ở GET /restock-tickets/{id}

    [JsonIgnore] public string MachineText => MachineCode ?? ("#" + MachineId);
    [JsonIgnore] public string StaffText => StaffName ?? "(chưa giao)";
    [JsonIgnore] public string StatusText => Labels.TicketStatusText(Status);
    [JsonIgnore] public int TrayTotal => ItemCount > 0 ? ItemCount : (Items?.Count ?? 0);
    [JsonIgnore] public string CreatedText => Labels.DateTimeText(CreatedAt);
    [JsonIgnore] public string CompletedText => Labels.DateTimeText(CompletedAt);
    [JsonIgnore] public bool IsFinished => Status == TicketStatus.Done || Status == TicketStatus.Cancelled;
}

/// <summary>Body của POST /restock-tickets.</summary>
public class CreateTicketRequest
{
    public int MachineId { get; set; }
    public int StaffId { get; set; }
    public string? Note { get; set; }
}

public class ConfirmRestockItem
{
    public int TrayId { get; set; }
    public int ActualQty { get; set; }
}

/// <summary>Body của POST /restock-tickets/{id}/confirm.</summary>
public class ConfirmRestockRequest
{
    public List<ConfirmRestockItem> Items { get; set; } = new();
}
