namespace AdminApp.Models;

// API.md B1 + File 02 mục 4:
// { "error": { "code": "...", "message": "...", "details": [ { "field": "...", "message": "..." } ] } }
// "details" chỉ có với VALIDATION_ERROR.

public sealed record FieldError(string Field, string Message);

public class ApiErrorBody
{
    public string? Code { get; set; }
    public string? Message { get; set; }
    public List<FieldError>? Details { get; set; }
}

public class ApiErrorResponse
{
    public ApiErrorBody? Error { get; set; }
}
