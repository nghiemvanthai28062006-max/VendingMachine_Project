using AdminApp.Infrastructure;
using AdminApp.Models;

namespace AdminApp.Api;

/// <summary>
/// Lỗi trả về từ Server (hoặc lỗi mạng). Message là tiếng Việt, hiện thẳng lên giao diện được.
/// </summary>
public sealed class ApiException : Exception
{
    public int HttpStatus { get; }
    public string Code { get; }
    public IReadOnlyList<FieldError> Details { get; }

    public ApiException(int httpStatus, string code, string message, IReadOnlyList<FieldError>? details = null)
        : base(message)
    {
        HttpStatus = httpStatus;
        Code = code;
        Details = details ?? Array.Empty<FieldError>();
    }

    public bool IsValidation => Code == ErrorCodes.ValidationError;
}
