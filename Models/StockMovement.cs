using System.ComponentModel.DataAnnotations;

namespace InventoryApi.Models;

public enum StockMovementType
{
    In = 1,
    Out = 2
}

public class StockMovement
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public StockMovementType Type { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    public int PreviousStock { get; set; }

    public int NewStock { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
