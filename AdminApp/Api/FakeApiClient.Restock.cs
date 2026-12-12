using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Api;

/// <summary>Phần giả lập cho Tiếp hàng (B6), Đơn hàng (B7) và Báo cáo (B8).</summary>
public sealed partial class FakeApiClient
{
    private static readonly (int Id, string Username, string FullName)[] StaffAccounts =
    {
        (2, "staff1", "Nhân viên 1"),
        (3, "staff2", "Nhân viên 2")
    };

    private readonly List<RestockTicket> _tickets = new();
    private readonly List<Order> _orders = new();
    private int _nextTicketId = 1;

    private void SeedRestockAndOrders()
    {
        // Một phiếu mẫu đang chờ staff1 nhận (máy M01: khay A2 sắp hết, B1 hết hàng).
        _tickets.Add(BuildTicket(1, 2, "Châm trước 10h"));

        // 45 đơn mẫu trong 10 ngày gần đây, giá trị cố định (Random có seed) để lần nào chạy cũng giống nhau.
        var rnd = new Random(42);
        var now = DateTimeOffset.Now;
        string[] pool =
        {
            OrderStatus.Completed, OrderStatus.Completed, OrderStatus.Completed, OrderStatus.Completed,
            OrderStatus.Completed, OrderStatus.Completed, OrderStatus.Completed, OrderStatus.Completed,
            OrderStatus.Refunded, OrderStatus.Expired, OrderStatus.PaymentFailed
        };
        string[] reasons = { "JAMMED", "DISPENSE_TIMEOUT", "DEVICE_NO_ACK" };
        var sellable = _trays.Where(t => t.ProductId != null).ToList();
        var drafts = new List<Order>();

        for (var i = 0; i < 45; i++)
        {
            var tray = sellable[rnd.Next(sellable.Count)];
            var machine = _machines.First(m => m.Id == tray.MachineId);
            var product = _products.First(p => p.Id == tray.ProductId);
            var created = now.AddDays(-rnd.Next(0, 10)).AddMinutes(-rnd.Next(0, 600));
            var status = pool[rnd.Next(pool.Length)];
            var paid = status is OrderStatus.Completed or OrderStatus.Refunded;

            var order = new Order
            {
                MachineId = machine.Id,
                MachineCode = machine.Code,
                TrayCode = tray.Code,
                ProductName = product.Name,
                Amount = product.Price,
                Status = status,
                CreatedAt = created,
                PaidAt = paid ? created.AddSeconds(20) : null,
                CompletedAt = status == OrderStatus.Completed ? created.AddSeconds(45) : null,
                Payment = new OrderPayment
                {
                    Status = paid ? "SUCCESS" : "FAILED",
                    Method = "QR_SIM",
                    TransactionCode = paid ? $"TXN-{created:yyyyMMdd}-{i + 1:0000}" : null
                }
            };
            if (status == OrderStatus.Refunded)
                order.Refund = new OrderRefund { Status = "COMPLETED", Amount = product.Price, Reason = reasons[rnd.Next(reasons.Length)] };
            drafts.Add(order);
        }

        var id = 1001;
        foreach (var o in drafts.OrderBy(o => o.CreatedAt))
        {
            o.Id = id++;
            _orders.Add(o);
        }
    }

    // ---------- B6: tiếp hàng ----------

    public async Task<List<RestockSuggestion>> GetRestockSuggestionsAsync(CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireAdmin();

        var result = new List<RestockSuggestion>();
        foreach (var m in _machines)
        {
            var trays = NeedRestock(m.Id);
            if (trays.Count == 0) continue;
            result.Add(new RestockSuggestion
            {
                MachineId = m.Id,
                MachineCode = m.Code,
                OutOfStockTrays = trays.Count(t => t.Quantity == 0),
                LowStockTrays = trays.Count(t => t.Quantity > 0),
                Trays = trays.Select(t => new SuggestionTray
                {
                    TrayId = t.Id, TrayCode = t.Code, ProductName = t.ProductName,
                    Quantity = t.Quantity, Capacity = t.Capacity, PlannedQty = t.Capacity - t.Quantity
                }).ToList()
            });
        }
        // Khẩn nhất lên đầu: nhiều khay hết hàng trước, rồi đến sắp hết (BR-15).
        return result.OrderByDescending(r => r.OutOfStockTrays).ThenByDescending(r => r.LowStockTrays).ToList();
    }

    public async Task<List<UserInfo>> GetStaffAsync(CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireAdmin();
        return StaffAccounts.Select(s => new UserInfo { Id = s.Id, Username = s.Username, FullName = s.FullName, Role = Roles.Staff }).ToList();
    }

    public async Task CreateRestockTicketAsync(CreateTicketRequest request, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireAdmin();
        _tickets.Add(BuildTicket(request.MachineId, request.StaffId, request.Note));
    }

    public async Task<List<RestockTicket>> GetRestockTicketsAsync(string? status = null, int? machineId = null, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireLogin();
        IEnumerable<RestockTicket> q = _tickets.Where(CanAccess); // Nhân viên chỉ thấy phiếu của mình
        if (!string.IsNullOrEmpty(status)) q = q.Where(t => t.Status == status);
        if (machineId.HasValue) q = q.Where(t => t.MachineId == machineId.Value);
        // Danh sách không kèm items (chỉ itemCount), giống Server thật.
        return q.OrderByDescending(t => t.Id).Select(t => new RestockTicket
        {
            Id = t.Id, MachineId = t.MachineId, MachineCode = t.MachineCode, MachineName = t.MachineName,
            StaffId = t.StaffId, StaffName = t.StaffName, Status = t.Status, Note = t.Note,
            CreatedAt = t.CreatedAt, CompletedAt = t.CompletedAt, ItemCount = t.Items?.Count ?? 0
        }).ToList();
    }

    public async Task<RestockTicket> GetRestockTicketAsync(int id, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireLogin();
        return FindTicket(id);
    }

    public async Task StartRestockTicketAsync(int id, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireLogin();
        var t = FindTicket(id);
        if (t.Status != TicketStatus.Open)
            throw new ApiException(409, "INVALID_STATE", "Chỉ nhận được phiếu đang ở trạng thái chờ nhận");
        t.Status = TicketStatus.InProgress;
    }

    public async Task ConfirmRestockTicketAsync(int id, ConfirmRestockRequest request, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireLogin();
        var t = FindTicket(id);
        if (t.IsFinished)
            throw new ApiException(409, "INVALID_STATE", "Phiếu đã hoàn tất hoặc đã hủy");

        // Bước 1: kiểm tra hết, nếu có lỗi thì không đổi gì (giống transaction).
        var applied = new List<(RestockItem Item, Tray Tray, int Qty)>();
        foreach (var r in request.Items)
        {
            var item = t.Items!.FirstOrDefault(i => i.TrayId == r.TrayId)
                       ?? throw new ApiException(400, ErrorCodes.ValidationError, "Khay không thuộc phiếu này");
            var tray = _trays.First(x => x.Id == item.TrayId);
            if (r.ActualQty < 0 || tray.Quantity + r.ActualQty > tray.Capacity)
                throw new ApiException(400, "EXCEEDS_CAPACITY",
                    $"Khay {tray.Code}: châm vượt sức chứa (tối đa thêm {tray.Capacity - tray.Quantity} chai)");
            applied.Add((item, tray, r.ActualQty));
        }

        // Bước 2: ghi (BR-14). Châm 0 chai thì không đóng cảnh báo.
        foreach (var (item, tray, qty) in applied)
        {
            tray.Quantity += qty;
            item.ActualQty = qty;
            if (qty <= 0) continue;
            foreach (var a in _alerts.Where(a => a.TrayId == tray.Id && !a.IsResolved
                                                 && (a.Type == AlertTypes.LowStock || a.Type == AlertTypes.OutOfStock)))
            {
                a.IsResolved = true;
                a.ResolvedAt = DateTimeOffset.Now;
                a.ResolvedBy = Session.User?.Id;
            }
        }
        t.Status = TicketStatus.Done;
        t.CompletedAt = DateTimeOffset.Now;
    }

    public async Task CancelRestockTicketAsync(int id, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireAdmin();
        var t = FindTicket(id);
        if (t.IsFinished)
            throw new ApiException(409, "INVALID_STATE", "Phiếu đã hoàn tất hoặc đã hủy");
        t.Status = TicketStatus.Cancelled;
    }

    // ---------- B7: đơn hàng ----------

    public async Task<PagedResult<Order>> GetOrdersAsync(DateTime? from, DateTime? to, string? status, int? machineId,
        int page, int pageSize, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireLogin();
        IEnumerable<Order> q = _orders;
        if (from.HasValue) q = q.Where(o => o.CreatedAt.Date >= from.Value.Date);
        if (to.HasValue) q = q.Where(o => o.CreatedAt.Date <= to.Value.Date);
        if (!string.IsNullOrEmpty(status)) q = q.Where(o => o.Status == status);
        if (machineId.HasValue) q = q.Where(o => o.MachineId == machineId.Value);

        var list = q.OrderByDescending(o => o.Id).ToList();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        return new PagedResult<Order>
        {
            Items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            Page = page,
            PageSize = pageSize,
            Total = list.Count
        };
    }

    public async Task<Order> GetOrderAsync(int id, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireLogin();
        return _orders.FirstOrDefault(o => o.Id == id)
               ?? throw new ApiException(404, "ORDER_NOT_FOUND", "Không tìm thấy đơn hàng");
    }

    // ---------- B8: báo cáo doanh thu ----------

    public async Task<RevenueReport> GetRevenueReportAsync(DateTime from, DateTime to, string groupBy, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireAdmin();
        if (from.Date > to.Date || (to.Date - from.Date).TotalDays >= 366)
            throw new ApiException(400, ErrorCodes.ValidationError, "Dữ liệu không hợp lệ",
                new[] { new FieldError("from", "Khoảng thời gian không hợp lệ (từ ngày phải trước đến ngày, tối đa 366 ngày)") });

        // Chỉ tính đơn COMPLETED theo ngày hoàn tất; đơn REFUNDED không tính (API.md B8).
        var done = _orders.Where(o => o.Status == OrderStatus.Completed && o.CompletedAt is { } c
                                      && c.Date >= from.Date && c.Date <= to.Date).ToList();

        string KeyOf(Order o) => groupBy switch
        {
            "machine" => o.MachineCode,
            "product" => o.ProductName,
            _ => o.CompletedAt!.Value.ToString("yyyy-MM-dd")
        };

        var rows = done.GroupBy(KeyOf).OrderBy(g => g.Key)
            .Select(g => new RevenueRow { Key = g.Key, Orders = g.Count(), Revenue = g.Sum(o => (long)o.Amount) })
            .ToList();

        var refunded = _orders
            .Where(o => o.Refund is { Status: "COMPLETED" } && o.CreatedAt.Date >= from.Date && o.CreatedAt.Date <= to.Date)
            .Sum(o => (long)o.Refund!.Amount);

        return new RevenueReport
        {
            From = from.ToString("yyyy-MM-dd"),
            To = to.ToString("yyyy-MM-dd"),
            GroupBy = groupBy,
            TotalRevenue = rows.Sum(r => r.Revenue),
            TotalOrders = done.Count,
            RefundedAmount = refunded,
            Rows = rows
        };
    }

    // ---------- Hàm phụ ----------

    private List<Tray> NeedRestock(int machineId) =>
        _trays.Where(t => t.MachineId == machineId && t.ProductId != null && t.Quantity <= t.LowStockThreshold)
              .OrderBy(t => t.Code).ToList();

    private RestockTicket BuildTicket(int machineId, int staffId, string? note)
    {
        var machine = _machines.FirstOrDefault(m => m.Id == machineId)
                      ?? throw new ApiException(404, "MACHINE_NOT_FOUND", "Không tìm thấy máy");
        var staff = StaffAccounts.FirstOrDefault(s => s.Id == staffId);
        if (staff.Id == 0)
            throw new ApiException(404, "STAFF_NOT_FOUND", "Không tìm thấy nhân viên");

        var items = NeedRestock(machineId).Select(t => new RestockItem
        {
            TrayId = t.Id, TrayCode = t.Code, ProductName = t.ProductName,
            Quantity = t.Quantity, Capacity = t.Capacity, PlannedQty = t.Capacity - t.Quantity
        }).ToList();
        if (items.Count == 0)
            throw new ApiException(409, "NOTHING_TO_RESTOCK", "Máy này chưa có khay nào cần châm");

        return new RestockTicket
        {
            Id = _nextTicketId++,
            MachineId = machine.Id, MachineCode = machine.Code, MachineName = machine.Name,
            StaffId = staff.Id, StaffName = staff.FullName,
            Status = TicketStatus.Open, Note = note, CreatedAt = DateTimeOffset.Now,
            ItemCount = items.Count, Items = items
        };
    }

    private bool CanAccess(RestockTicket t) => Session.IsAdmin || t.StaffId == Session.User?.Id;

    private RestockTicket FindTicket(int id)
    {
        var t = _tickets.FirstOrDefault(x => x.Id == id)
                ?? throw new ApiException(404, "TICKET_NOT_FOUND", "Không tìm thấy phiếu tiếp hàng");
        if (!CanAccess(t))
            throw new ApiException(403, "FORBIDDEN", "Bạn không được giao phiếu này.");
        return t;
    }

    private void RequireLogin()
    {
        if (!Session.IsLoggedIn)
            throw new ApiException(401, ErrorCodes.Unauthorized, "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.");
    }
}
