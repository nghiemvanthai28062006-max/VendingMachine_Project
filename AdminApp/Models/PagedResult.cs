namespace AdminApp.Models;

// API.md B1: { "items": [...], "page": 1, "pageSize": 20, "total": 57 }
// Dùng cho GET /orders ở mốc M4.

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int Total { get; set; }
}
