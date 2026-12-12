using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Api;

/// <summary>
/// Cổng duy nhất để Form nói chuyện với Server. Có hai bản cài đặt:
/// ApiClient (REST thật) và FakeApiClient (dữ liệu mẫu trong API.md).
/// Form chỉ biết interface này nên đổi Fake sang thật mà không sửa Form.
/// Các hàm lỗi nghiệp vụ đều ném ApiException.
/// </summary>
public interface IApiClient
{
    AppSession Session { get; }

    /// <summary>Mô tả điểm cuối đang dùng, hiển thị ở màn hình đăng nhập để dễ gỡ lỗi (cổng 5000/5100).</summary>
    string Endpoint { get; }

    /// <summary>Bật khi token hết hạn / bị từ chối (401 UNAUTHORIZED): UI phải đưa người dùng về đăng nhập.</summary>
    event Action? SessionExpired;

    // B2
    Task<LoginResponse> LoginAsync(string username, string password, CancellationToken ct = default);
    void Logout();

    // B3 - sản phẩm
    Task<List<Product>> GetProductsAsync(CancellationToken ct = default);
    Task<Product> CreateProductAsync(ProductRequest request, CancellationToken ct = default);
    Task<Product> UpdateProductAsync(int id, ProductRequest request, CancellationToken ct = default);
    Task SetProductActiveAsync(int id, bool isActive, CancellationToken ct = default);

    // B4 - máy và khay
    Task<List<Machine>> GetMachinesAsync(CancellationToken ct = default);
    Task<Machine> CreateMachineAsync(MachineCreateRequest request, CancellationToken ct = default);
    Task<Machine> UpdateMachineAsync(int id, MachineUpdateRequest request, CancellationToken ct = default);
    Task<List<Tray>> GetTraysAsync(int machineId, CancellationToken ct = default);
    Task<Tray> CreateTrayAsync(int machineId, TrayCreateRequest request, CancellationToken ct = default);
    Task<Tray> UpdateTrayAsync(int trayId, TrayUpdateRequest request, CancellationToken ct = default);

    // B5 - cảnh báo
    Task<List<Alert>> GetAlertsAsync(bool? resolved = null, int? machineId = null, string? type = null, CancellationToken ct = default);
    Task<Alert> ResolveAlertAsync(int alertId, CancellationToken ct = default);

    // B6 - tiếp hàng
    Task<List<RestockSuggestion>> GetRestockSuggestionsAsync(CancellationToken ct = default);          // Admin
    Task<List<UserInfo>> GetStaffAsync(CancellationToken ct = default);                                 // Admin
    Task CreateRestockTicketAsync(CreateTicketRequest request, CancellationToken ct = default);        // Admin
    Task<List<RestockTicket>> GetRestockTicketsAsync(string? status = null, int? machineId = null, CancellationToken ct = default);
    Task<RestockTicket> GetRestockTicketAsync(int id, CancellationToken ct = default);
    Task StartRestockTicketAsync(int id, CancellationToken ct = default);
    Task ConfirmRestockTicketAsync(int id, ConfirmRestockRequest request, CancellationToken ct = default);
    Task CancelRestockTicketAsync(int id, CancellationToken ct = default);                              // Admin

    // B7 - đơn hàng (chỉ đọc)
    Task<PagedResult<Order>> GetOrdersAsync(DateTime? from, DateTime? to, string? status, int? machineId,
        int page, int pageSize, CancellationToken ct = default);
    Task<Order> GetOrderAsync(int id, CancellationToken ct = default);

    // B8 - báo cáo doanh thu (Admin)
    Task<RevenueReport> GetRevenueReportAsync(DateTime from, DateTime to, string groupBy, CancellationToken ct = default);
}
