namespace AdminApp.Models;

// API.md B3

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int VolumeMl { get; set; }
    public int Price { get; set; }          // VNĐ, số nguyên
    public string? ImageUrl { get; set; }   // vắng mặt = null
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Body của POST /products và PUT /products/{id}.</summary>
public class ProductRequest
{
    public string Name { get; set; } = "";
    public int VolumeMl { get; set; }
    public int Price { get; set; }
    public string? ImageUrl { get; set; }
}

/// <summary>Body của PATCH /products/{id}/active.</summary>
public class SetActiveRequest
{
    public bool IsActive { get; set; }
}
