using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Api;

/// <summary>
/// Bản giả lập trong bộ nhớ, dữ liệu theo ví dụ trong API.md, để làm giao diện khi Server chưa chạy.
/// Có kiểm tra dữ liệu và trả VALIDATION_ERROR kèm details để thử tô đỏ ô nhập.
/// Tài khoản: admin / Admin@123, staff1 / Staff@123.
/// </summary>
public sealed partial class FakeApiClient : IApiClient
{
    private const int Delay = 150; // mô phỏng độ trễ mạng

    private readonly List<Product> _products;
    private readonly List<Machine> _machines;
    private readonly List<Tray> _trays;
    private readonly List<Alert> _alerts;
    private int _nextProductId = 4, _nextMachineId = 3, _nextTrayId = 8;

    public AppSession Session { get; } = new();
    public string Endpoint => "(dữ liệu giả lập - Fake)";
    public event Action? SessionExpired { add { } remove { } }

    public FakeApiClient()
    {
        var now = DateTimeOffset.Now;
        _products = new()
        {
            new() { Id = 1, Name = "Nước suối", VolumeMl = 500, Price = 5000, ImageUrl = "/images/nuoc-suoi.png", IsActive = true, CreatedAt = now.AddDays(-30) },
            new() { Id = 2, Name = "Pepsi", VolumeMl = 330, Price = 12000, ImageUrl = "/images/pepsi.png", IsActive = true, CreatedAt = now.AddDays(-30) },
            new() { Id = 3, Name = "Trà xanh", VolumeMl = 455, Price = 10000, ImageUrl = "/images/tra-xanh.png", IsActive = false, CreatedAt = now.AddDays(-10) },
        };
        _machines = new()
        {
            new() { Id = 1, Code = "M01", Name = "Máy sảnh A1", Location = "Sảnh tòa A1", Status = MachineStatus.Active, LastHeartbeat = now.AddSeconds(-10), Connection = ConnectionState.Online },
            new() { Id = 2, Code = "M02", Name = "Máy thư viện", Location = "Thư viện Tạ Quang Bửu", Status = MachineStatus.Active, LastHeartbeat = null, Connection = ConnectionState.Offline },
        };
        _trays = new()
        {
            new() { Id = 1, MachineId = 1, Code = "A1", ProductId = 1, ProductName = "Nước suối", Quantity = 8, Capacity = 10, LowStockThreshold = 2 },
            new() { Id = 2, MachineId = 1, Code = "A2", ProductId = 2, ProductName = "Pepsi", Quantity = 2, Capacity = 10, LowStockThreshold = 2 },
            new() { Id = 4, MachineId = 1, Code = "B1", ProductId = 2, ProductName = "Pepsi", Quantity = 0, Capacity = 10, LowStockThreshold = 2 },
            new() { Id = 7, MachineId = 1, Code = "B4", Quantity = 0, Capacity = 10, LowStockThreshold = 2 },
            new() { Id = 20, MachineId = 2, Code = "A1", ProductId = 1, ProductName = "Nước suối", Quantity = 6, Capacity = 10, LowStockThreshold = 2 },
            new() { Id = 21, MachineId = 2, Code = "B1", ProductId = 2, ProductName = "Pepsi", Quantity = 5, Capacity = 10, LowStockThreshold = 2 },
        };
        _alerts = new()
        {
            new() { Id = 2, MachineId = 1, TrayId = 4, Type = AlertTypes.OutOfStock, Message = "Máy M01 khay B1 (Pepsi) đã hết hàng", CreatedAt = now.AddMinutes(-40) },
            new() { Id = 1, MachineId = 1, TrayId = 1, Type = AlertTypes.Jammed, Message = "Máy M01 khay A1 (Nước suối) bị kẹt hàng", CreatedAt = now.AddHours(-2) },
            new() { Id = 3, MachineId = 1, TrayId = 2, Type = AlertTypes.LowStock, Message = "Máy M01 khay A2 (Pepsi) sắp hết hàng (còn 2)", CreatedAt = now.AddMinutes(-25) },
        };

        SeedRestockAndOrders();
    }

    // ---------- B2 ----------

    public async Task<LoginResponse> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        UserInfo? user = (username, password) switch
        {
            ("admin", "Admin@123") => new() { Id = 1, Username = "admin", FullName = "Quản trị viên", Role = Roles.Admin },
            ("staff1", "Staff@123") => new() { Id = 2, Username = "staff1", FullName = "Nhân viên 1", Role = Roles.Staff },
            ("staff2", "Staff@123") => new() { Id = 3, Username = "staff2", FullName = "Nhân viên 2", Role = Roles.Staff },
            _ => null
        };
        if (user is null)
            throw new ApiException(401, ErrorCodes.InvalidCredentials, "Sai tài khoản hoặc mật khẩu");

        var response = new LoginResponse { Token = "fake-token", ExpiresAt = DateTimeOffset.Now.AddHours(8), User = user };
        Session.Start(response);
        return response;
    }

    public void Logout() => Session.Clear();

    // ---------- B3 ----------

    public async Task<List<Product>> GetProductsAsync(CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        return _products.ToList();
    }

    public async Task<Product> CreateProductAsync(ProductRequest request, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireAdmin();
        ValidateProduct(request);
        var product = new Product
        {
            Id = _nextProductId++, Name = request.Name, VolumeMl = request.VolumeMl, Price = request.Price,
            ImageUrl = request.ImageUrl, IsActive = true, CreatedAt = DateTimeOffset.Now
        };
        _products.Add(product);
        return product;
    }

    public async Task<Product> UpdateProductAsync(int id, ProductRequest request, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireAdmin();
        ValidateProduct(request);
        var p = _products.FirstOrDefault(x => x.Id == id)
                ?? throw new ApiException(404, "PRODUCT_NOT_FOUND", "Không tìm thấy sản phẩm");
        p.Name = request.Name; p.VolumeMl = request.VolumeMl; p.Price = request.Price; p.ImageUrl = request.ImageUrl;
        return p;
    }

    public async Task SetProductActiveAsync(int id, bool isActive, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireAdmin();
        var p = _products.FirstOrDefault(x => x.Id == id)
                ?? throw new ApiException(404, "PRODUCT_NOT_FOUND", "Không tìm thấy sản phẩm");
        p.IsActive = isActive;
    }

    private static void ValidateProduct(ProductRequest r)
    {
        var d = new List<FieldError>();
        if (string.IsNullOrWhiteSpace(r.Name)) d.Add(new("name", "Tên sản phẩm không được để trống"));
        if (r.VolumeMl <= 0) d.Add(new("volumeMl", "Dung tích phải lớn hơn 0"));
        if (r.Price < 0) d.Add(new("price", "Giá phải lớn hơn hoặc bằng 0"));
        if (d.Count > 0) throw new ApiException(400, ErrorCodes.ValidationError, "Dữ liệu không hợp lệ", d);
    }

    // ---------- B4 ----------

    public async Task<List<Machine>> GetMachinesAsync(CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        return _machines.ToList();
    }

    public async Task<Machine> CreateMachineAsync(MachineCreateRequest request, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireAdmin();
        var d = new List<FieldError>();
        if (string.IsNullOrWhiteSpace(request.Code)) d.Add(new("code", "Mã máy không được để trống"));
        else if (request.Code.Length > 20) d.Add(new("code", "Mã máy tối đa 20 ký tự"));
        if (string.IsNullOrWhiteSpace(request.Name)) d.Add(new("name", "Tên máy không được để trống"));
        if (d.Count > 0) throw new ApiException(400, ErrorCodes.ValidationError, "Dữ liệu không hợp lệ", d);
        if (_machines.Any(m => m.Code == request.Code))
            throw new ApiException(409, ErrorCodes.DuplicateCode, "Mã máy đã tồn tại");

        var machine = new Machine
        {
            Id = _nextMachineId++, Code = request.Code, Name = request.Name, Location = request.Location,
            Status = MachineStatus.Active, Connection = ConnectionState.Offline
        };
        _machines.Add(machine);
        return machine;
    }

    public async Task<Machine> UpdateMachineAsync(int id, MachineUpdateRequest request, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireAdmin();
        var m = _machines.FirstOrDefault(x => x.Id == id)
                ?? throw new ApiException(404, "MACHINE_NOT_FOUND", "Không tìm thấy máy");
        if (request.Status != MachineStatus.Active && request.Status != MachineStatus.Maintenance)
            throw new ApiException(400, ErrorCodes.ValidationError, "Dữ liệu không hợp lệ",
                new[] { new FieldError("status", "Trạng thái chỉ nhận ACTIVE hoặc MAINTENANCE") });
        m.Name = request.Name; m.Location = request.Location; m.Status = request.Status;
        return m;
    }

    public async Task<List<Tray>> GetTraysAsync(int machineId, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        if (_machines.All(m => m.Id != machineId))
            throw new ApiException(404, "MACHINE_NOT_FOUND", "Không tìm thấy máy");
        return _trays.Where(t => t.MachineId == machineId).OrderBy(t => t.Code).ToList();
    }

    public async Task<Tray> CreateTrayAsync(int machineId, TrayCreateRequest request, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireAdmin();
        if (_machines.All(m => m.Id != machineId))
            throw new ApiException(404, "MACHINE_NOT_FOUND", "Không tìm thấy máy");

        var d = new List<FieldError>();
        if (string.IsNullOrWhiteSpace(request.Code)) d.Add(new("code", "Mã khay không được để trống"));
        else if (request.Code.Length > 10) d.Add(new("code", "Mã khay tối đa 10 ký tự"));
        if (request.Capacity is < 1 or > 30) d.Add(new("capacity", "Sức chứa phải từ 1 đến 30"));
        if (request.Quantity < 0 || request.Quantity > request.Capacity) d.Add(new("quantity", "Số chai phải từ 0 đến sức chứa"));
        if (d.Count > 0) throw new ApiException(400, ErrorCodes.ValidationError, "Dữ liệu không hợp lệ", d);

        if (_trays.Any(t => t.MachineId == machineId && t.Code == request.Code))
            throw new ApiException(409, ErrorCodes.DuplicateCode, "Máy đã có khay mã này");

        var product = request.ProductId is int pid
            ? _products.FirstOrDefault(p => p.Id == pid) ?? throw new ApiException(404, "PRODUCT_NOT_FOUND", "Không tìm thấy sản phẩm")
            : null;

        var tray = new Tray
        {
            Id = _nextTrayId++, MachineId = machineId, Code = request.Code, ProductId = product?.Id, ProductName = product?.Name,
            Quantity = request.Quantity, Capacity = request.Capacity, LowStockThreshold = request.LowStockThreshold
        };
        _trays.Add(tray);
        return tray;
    }

    public async Task<Tray> UpdateTrayAsync(int trayId, TrayUpdateRequest request, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        RequireAdmin();
        var t = _trays.FirstOrDefault(x => x.Id == trayId)
                ?? throw new ApiException(404, "TRAY_NOT_FOUND", "Không tìm thấy khay");

        var d = new List<FieldError>();
        if (request.Capacity is < 1 or > 30) d.Add(new("capacity", "Sức chứa phải từ 1 đến 30"));
        else if (request.Capacity < t.Quantity) d.Add(new("capacity", "Sức chứa không được nhỏ hơn số chai hiện có"));
        if (d.Count > 0) throw new ApiException(400, ErrorCodes.ValidationError, "Dữ liệu không hợp lệ", d);

        var product = request.ProductId is int pid
            ? _products.FirstOrDefault(p => p.Id == pid) ?? throw new ApiException(404, "PRODUCT_NOT_FOUND", "Không tìm thấy sản phẩm")
            : null;
        t.ProductId = product?.Id; t.ProductName = product?.Name;
        t.Capacity = request.Capacity; t.LowStockThreshold = request.LowStockThreshold;
        return t;
    }

    // ---------- B5 ----------

    public async Task<List<Alert>> GetAlertsAsync(bool? resolved = null, int? machineId = null, string? type = null, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        IEnumerable<Alert> q = _alerts;
        if (resolved.HasValue) q = q.Where(a => a.IsResolved == resolved.Value);
        if (machineId.HasValue) q = q.Where(a => a.MachineId == machineId.Value);
        if (!string.IsNullOrEmpty(type)) q = q.Where(a => a.Type == type);
        var list = q.OrderByDescending(a => a.CreatedAt).ToList();

        // Cảnh báo ảo MACHINE_OFFLINE: chỉ khi lọc resolved=false hoặc không lọc (API.md B5).
        if (resolved != true && (string.IsNullOrEmpty(type) || type == AlertTypes.MachineOffline))
        {
            foreach (var m in _machines.Where(m => m.Connection == ConnectionState.Offline && (!machineId.HasValue || machineId == m.Id)))
                list.Add(new Alert { MachineId = m.Id, Type = AlertTypes.MachineOffline, Message = $"Máy {m.Code} mất kết nối", Virtual = true });
        }
        return list;
    }

    public async Task<Alert> ResolveAlertAsync(int alertId, CancellationToken ct = default)
    {
        await Task.Delay(Delay, ct);
        var a = _alerts.FirstOrDefault(x => x.Id == alertId)
                ?? throw new ApiException(404, "ALERT_NOT_FOUND", "Không tìm thấy cảnh báo");
        if (a.IsResolved) throw new ApiException(409, "INVALID_STATE", "Cảnh báo đã được xử lý rồi");
        a.IsResolved = true; a.ResolvedAt = DateTimeOffset.Now; a.ResolvedBy = Session.User?.Id;
        return a;
    }

    private void RequireAdmin()
    {
        if (!Session.IsAdmin)
            throw new ApiException(403, "FORBIDDEN", "Bạn không có quyền thực hiện thao tác này.");
    }
}
