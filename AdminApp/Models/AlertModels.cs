using System.Text.Json.Serialization;
using AdminApp.Infrastructure;

namespace AdminApp.Models;

// API.md B5

public class Alert
{
    public int? Id { get; set; }               // cảnh báo ảo (MACHINE_OFFLINE) không có id
    public int MachineId { get; set; }
    public int? TrayId { get; set; }
    public string Type { get; set; } = "";     // LOW_STOCK / OUT_OF_STOCK / JAMMED / MACHINE_OFFLINE
    public string Message { get; set; } = "";
    public bool IsResolved { get; set; }
    public DateTimeOffset? CreatedAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public int? ResolvedBy { get; set; }
    public bool Virtual { get; set; }          // true = ảo, không đóng được

    [JsonIgnore] public bool CanResolve => !Virtual && Id.HasValue && !IsResolved;

    // Cột hiển thị cho lưới (không thuộc JSON)
    [JsonIgnore] public string TypeText => Labels.AlertTypeText(Type);
    [JsonIgnore] public string StateText => Virtual ? "Tự động" : IsResolved ? "Đã xử lý" : "Chưa xử lý";
    [JsonIgnore] public string CreatedText => Labels.DateTimeText(CreatedAt);
    [JsonIgnore] public string ResolvedText => Labels.DateTimeText(ResolvedAt);
}
