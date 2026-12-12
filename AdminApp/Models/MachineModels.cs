using System.Text.Json.Serialization;
using AdminApp.Infrastructure;

namespace AdminApp.Models;

// API.md B4

public class Machine
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Location { get; set; }
    public string Status { get; set; } = "";               // ACTIVE / MAINTENANCE
    public DateTimeOffset? LastHeartbeat { get; set; }     // vắng mặt = null
    public string Connection { get; set; } = "";           // ONLINE / OFFLINE (Server tính lúc đọc)

    // Cột hiển thị cho lưới (không thuộc JSON)
    [JsonIgnore] public string StatusText => Labels.MachineStatusText(Status);
    [JsonIgnore] public string ConnectionText => Labels.ConnectionText(Connection);
    [JsonIgnore] public string LastHeartbeatText => Labels.DateTimeText(LastHeartbeat, "dd/MM/yyyy HH:mm:ss");
}

/// <summary>POST /machines. code tối đa 20 ký tự, name tối đa 100, location tối đa 200.</summary>
public class MachineCreateRequest
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Location { get; set; }
}

/// <summary>PUT /machines/{id}. Không đổi được code; status chỉ ACTIVE hoặc MAINTENANCE.</summary>
public class MachineUpdateRequest
{
    public string Name { get; set; } = "";
    public string? Location { get; set; }
    public string Status { get; set; } = "";
}

public class Tray
{
    public int Id { get; set; }
    public int MachineId { get; set; }
    public string Code { get; set; } = "";
    public int? ProductId { get; set; }         // khay trống: vắng mặt
    public string? ProductName { get; set; }
    public int Quantity { get; set; }
    public int Capacity { get; set; }
    public int LowStockThreshold { get; set; }

    [JsonIgnore] public string ProductText => ProductName ?? "(khay trống)";
}

/// <summary>POST /machines/{id}/trays. quantity chỉ nhập được lúc tạo; capacity 1..30 (BR-22).</summary>
public class TrayCreateRequest
{
    public string Code { get; set; } = "";
    public int? ProductId { get; set; }
    public int Quantity { get; set; }
    public int Capacity { get; set; }
    public int LowStockThreshold { get; set; } = 2;
}

/// <summary>PUT /trays/{id}. Không có quantity và code; capacity không nhỏ hơn số chai hiện có.</summary>
public class TrayUpdateRequest
{
    public int? ProductId { get; set; }
    public int Capacity { get; set; }
    public int LowStockThreshold { get; set; }
}
