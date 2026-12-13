using InventoryApi.DTOs;
using InventoryApi.Models;

namespace InventoryApi.Interfaces;

public record StockOperationResult(
    StockMovementResponseDto? Movement,
    string? Error = null,
    bool NotFound = false
);

public interface IStockService
{
    Task<StockOperationResult> MoveAsync(
        StockMovementRequestDto request,
        StockMovementType type);

    Task<List<StockMovementResponseDto>> GetMovementsAsync(
        int? productId = null);
}
