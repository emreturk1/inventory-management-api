using System.ComponentModel.DataAnnotations;

namespace InventoryApi.DTOs;

public class ProductQueryDto
{
    [MaxLength(100)]
    public string? Search { get; set; }

    [Range(1, int.MaxValue)]
    public int? CategoryId { get; set; }

    [Range(0, int.MaxValue)]
    public int? MinPrice { get; set; }

    [Range(0, int.MaxValue)]
    public int? MaxPrice { get; set; }

    public bool? IsActive { get; set; }

    public bool? LowStock { get; set; }

    [RegularExpression("^(name|price|stock|date)$")]
    public string SortBy { get; set; } = "name";

    public bool Descending { get; set; } = false;

    [Range(1, 1000000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}