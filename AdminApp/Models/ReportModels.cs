namespace AdminApp.Models;

// API.md B8: GET /reports/revenue?from=&to=&groupBy=day|machine|product (chỉ Admin).
// Doanh thu chỉ tính đơn COMPLETED; đơn REFUNDED không tính.

public class RevenueRow
{
    public string Key { get; set; } = "";   // ngày (yyyy-MM-dd), mã máy hoặc tên sản phẩm
    public int Orders { get; set; }
    public long Revenue { get; set; }
}

public class RevenueReport
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string GroupBy { get; set; } = "";
    public long TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public long RefundedAmount { get; set; }
    public List<RevenueRow> Rows { get; set; } = new();
}
