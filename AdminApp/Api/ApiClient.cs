using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Api;

/// <summary>Bản gọi REST thật tới Server (API.md Phần B). Gắn JWT vào mọi request sau khi đăng nhập.</summary>
public sealed class ApiClient : IApiClient
{
    private readonly HttpClient _http;

    public AppSession Session { get; } = new();
    public string Endpoint { get; }
    public event Action? SessionExpired;

    public ApiClient(string baseUrl)
    {
        // BaseAddress phải kết thúc bằng "/" và các đường dẫn bên dưới KHÔNG bắt đầu bằng "/",
        // nếu không "/api" sẽ bị cắt mất.
        var normalized = baseUrl.TrimEnd('/') + "/";
        Endpoint = normalized;
        _http = new HttpClient
        {
            BaseAddress = new Uri(normalized),
            Timeout = TimeSpan.FromSeconds(15)
        };
    }

    // ---------- B2: đăng nhập ----------

    public async Task<LoginResponse> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var result = await SendAsync<LoginResponse>(HttpMethod.Post, "auth/login",
            new LoginRequest { Username = username, Password = password }, ct);
        Session.Start(result);
        return result;
    }

    public void Logout() => Session.Clear();

    // ---------- B3: sản phẩm ----------

    public Task<List<Product>> GetProductsAsync(CancellationToken ct = default)
        => SendAsync<List<Product>>(HttpMethod.Get, "products", null, ct);

    public Task<Product> CreateProductAsync(ProductRequest request, CancellationToken ct = default)
        => SendAsync<Product>(HttpMethod.Post, "products", request, ct);

    public Task<Product> UpdateProductAsync(int id, ProductRequest request, CancellationToken ct = default)
        => SendAsync<Product>(HttpMethod.Put, $"products/{id}", request, ct);

    public Task SetProductActiveAsync(int id, bool isActive, CancellationToken ct = default)
        => SendAsync(HttpMethod.Patch, $"products/{id}/active", new SetActiveRequest { IsActive = isActive }, ct);

    // ---------- B4: máy và khay ----------

    public Task<List<Machine>> GetMachinesAsync(CancellationToken ct = default)
        => SendAsync<List<Machine>>(HttpMethod.Get, "machines", null, ct);

    public Task<Machine> CreateMachineAsync(MachineCreateRequest request, CancellationToken ct = default)
        => SendAsync<Machine>(HttpMethod.Post, "machines", request, ct);

    public Task<Machine> UpdateMachineAsync(int id, MachineUpdateRequest request, CancellationToken ct = default)
        => SendAsync<Machine>(HttpMethod.Put, $"machines/{id}", request, ct);

    public Task<List<Tray>> GetTraysAsync(int machineId, CancellationToken ct = default)
        => SendAsync<List<Tray>>(HttpMethod.Get, $"machines/{machineId}/trays", null, ct);

    public Task<Tray> CreateTrayAsync(int machineId, TrayCreateRequest request, CancellationToken ct = default)
        => SendAsync<Tray>(HttpMethod.Post, $"machines/{machineId}/trays", request, ct);

    public Task<Tray> UpdateTrayAsync(int trayId, TrayUpdateRequest request, CancellationToken ct = default)
        => SendAsync<Tray>(HttpMethod.Put, $"trays/{trayId}", request, ct);

    // ---------- B5: cảnh báo ----------

    public Task<List<Alert>> GetAlertsAsync(bool? resolved = null, int? machineId = null, string? type = null, CancellationToken ct = default)
    {
        var query = new List<string>();
        if (resolved.HasValue) query.Add("resolved=" + (resolved.Value ? "true" : "false"));
        if (machineId.HasValue) query.Add("machineId=" + machineId.Value);
        if (!string.IsNullOrWhiteSpace(type)) query.Add("type=" + Uri.EscapeDataString(type));

        var path = "alerts" + (query.Count > 0 ? "?" + string.Join("&", query) : "");
        return SendAsync<List<Alert>>(HttpMethod.Get, path, null, ct);
    }

    public Task<Alert> ResolveAlertAsync(int alertId, CancellationToken ct = default)
        => SendAsync<Alert>(HttpMethod.Post, $"alerts/{alertId}/resolve", null, ct);

    // ---------- B6: tiếp hàng ----------
    // Các hàm tạo/nhận/xác nhận/hủy phiếu không đọc nội dung trả về (API.md chưa ghi rõ), chỉ cần thành công hay lỗi.

    public Task<List<RestockSuggestion>> GetRestockSuggestionsAsync(CancellationToken ct = default)
        => SendListAsync<RestockSuggestion>("restock/suggestions", ct);

    public Task<List<UserInfo>> GetStaffAsync(CancellationToken ct = default)
        => SendListAsync<UserInfo>("staff", ct);

    public Task CreateRestockTicketAsync(CreateTicketRequest request, CancellationToken ct = default)
        => SendAsync(HttpMethod.Post, "restock-tickets", request, ct);

    public Task<List<RestockTicket>> GetRestockTicketsAsync(string? status = null, int? machineId = null, CancellationToken ct = default)
        => SendListAsync<RestockTicket>(WithQuery("restock-tickets",
            ("status", status), ("machineId", machineId?.ToString())), ct);

    public Task<RestockTicket> GetRestockTicketAsync(int id, CancellationToken ct = default)
        => SendAsync<RestockTicket>(HttpMethod.Get, $"restock-tickets/{id}", null, ct);

    public Task StartRestockTicketAsync(int id, CancellationToken ct = default)
        => SendAsync(HttpMethod.Post, $"restock-tickets/{id}/start", null, ct);

    public Task ConfirmRestockTicketAsync(int id, ConfirmRestockRequest request, CancellationToken ct = default)
        => SendAsync(HttpMethod.Post, $"restock-tickets/{id}/confirm", request, ct);

    public Task CancelRestockTicketAsync(int id, CancellationToken ct = default)
        => SendAsync(HttpMethod.Post, $"restock-tickets/{id}/cancel", null, ct);

    // ---------- B7: đơn hàng ----------

    public Task<PagedResult<Order>> GetOrdersAsync(DateTime? from, DateTime? to, string? status, int? machineId,
        int page, int pageSize, CancellationToken ct = default)
        => SendAsync<PagedResult<Order>>(HttpMethod.Get, WithQuery("orders",
            ("from", DateText(from)), ("to", DateText(to)), ("status", status),
            ("machineId", machineId?.ToString()),
            ("page", page.ToString()), ("pageSize", pageSize.ToString())), null, ct);

    public Task<Order> GetOrderAsync(int id, CancellationToken ct = default)
        => SendAsync<Order>(HttpMethod.Get, $"orders/{id}", null, ct);

    // ---------- B8: báo cáo ----------

    public Task<RevenueReport> GetRevenueReportAsync(DateTime from, DateTime to, string groupBy, CancellationToken ct = default)
        => SendAsync<RevenueReport>(HttpMethod.Get, WithQuery("reports/revenue",
            ("from", DateText(from)), ("to", DateText(to)), ("groupBy", groupBy)), null, ct);

    // ---------- Tiện ích dựng URL ----------

    private static string? DateText(DateTime? value) => value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string WithQuery(string path, params (string Key, string? Value)[] pairs)
    {
        var parts = pairs
            .Where(p => !string.IsNullOrEmpty(p.Value))
            .Select(p => p.Key + "=" + Uri.EscapeDataString(p.Value!))
            .ToList();
        return parts.Count == 0 ? path : path + "?" + string.Join("&", parts);
    }

    // ---------- Lõi gửi request ----------

    /// <summary>
    /// Đọc danh sách, chấp nhận cả hai dạng: mảng trần [ ... ] hoặc { "items": [ ... ] } (có phân trang).
    /// Dùng cho các endpoint mà API.md chưa ghi chắc dạng trả về.
    /// </summary>
    private async Task<List<T>> SendListAsync<T>(string path, CancellationToken ct)
    {
        using var response = await SendRawAsync(HttpMethod.Get, path, null, ct);
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("items", out var items))
                root = items;
            return root.Deserialize<List<T>>(JsonDefaults.Options) ?? new List<T>();
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new ApiException((int)response.StatusCode, "BAD_RESPONSE",
                "Dữ liệu Server trả về không đúng định dạng: " + ex.Message);
        }
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var response = await SendRawAsync(method, path, body, ct);
        try
        {
            var result = await response.Content.ReadFromJsonAsync<T>(JsonDefaults.Options, ct);
            if (result is null)
                throw new ApiException((int)response.StatusCode, "EMPTY_RESPONSE", "Server trả về dữ liệu rỗng.");
            return result;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new ApiException((int)response.StatusCode, "BAD_RESPONSE",
                "Dữ liệu Server trả về không đúng định dạng: " + ex.Message);
        }
    }

    private async Task SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var response = await SendRawAsync(method, path, body, ct);
    }

    /// <summary>Gửi request, trả response thành công; mọi trường hợp lỗi đều ném ApiException.</summary>
    private async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);

        var hadToken = Session.Token != null;
        if (hadToken)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);
        if (body != null)
            request.Content = JsonContent.Create(body, options: JsonDefaults.Options);

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, ct);
        }
        catch (HttpRequestException)
        {
            throw new ApiException(0, ErrorCodes.NetworkError,
                $"Không kết nối được Server ({Endpoint}). Hãy kiểm tra Server đã chạy và cổng đã đúng chưa " +
                "(hoặc đặt Api:UseFake=true trong appsettings.Local.json để dùng dữ liệu giả).");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new ApiException(0, "TIMEOUT", "Server phản hồi quá lâu, vui lòng thử lại.");
        }

        if (response.IsSuccessStatusCode) return response;

        using (response)
        {
            throw await ToExceptionAsync(response, hadToken, ct);
        }
    }

    private async Task<ApiException> ToExceptionAsync(HttpResponseMessage response, bool hadToken, CancellationToken ct)
    {
        ApiErrorBody? error = null;
        try
        {
            var wrapper = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonDefaults.Options, ct);
            error = wrapper?.Error;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // Body rỗng hoặc không phải JSON (vd 401 mặc định của middleware JWT): dùng mã mặc định bên dưới.
        }

        var status = (int)response.StatusCode;
        var code = error?.Code ?? DefaultCode(response.StatusCode);
        var message = error?.Message ?? DefaultMessage(response.StatusCode);

        // Token hết hạn: chỉ báo khi đang đăng nhập (đăng nhập sai mật khẩu cũng là 401 nhưng có body INVALID_CREDENTIALS).
        if (response.StatusCode == HttpStatusCode.Unauthorized && hadToken && code == ErrorCodes.Unauthorized)
        {
            Session.Clear();
            SessionExpired?.Invoke();
        }

        return new ApiException(status, code, message, error?.Details);
    }

    private static string DefaultCode(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized => ErrorCodes.Unauthorized,
        HttpStatusCode.Forbidden => "FORBIDDEN",
        HttpStatusCode.NotFound => "NOT_FOUND",
        HttpStatusCode.BadRequest => ErrorCodes.ValidationError,
        HttpStatusCode.Conflict => "CONFLICT",
        _ => "SERVER_ERROR"
    };

    private static string DefaultMessage(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.",
        HttpStatusCode.Forbidden => "Bạn không có quyền thực hiện thao tác này.",
        HttpStatusCode.NotFound => "Không tìm thấy dữ liệu yêu cầu.",
        HttpStatusCode.BadRequest => "Dữ liệu không hợp lệ.",
        HttpStatusCode.Conflict => "Thao tác không hợp lệ ở trạng thái hiện tại.",
        _ => "Lỗi Server (" + (int)status + ")."
    };
}
