using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AdminApp.Infrastructure;

/// <summary>
/// Một quy ước JSON cho cả App (File 02, mục 10.6 và 10.7):
/// camelCase, không phân biệt hoa thường khi đọc, bỏ trường null khi ghi.
/// </summary>
public static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
}
