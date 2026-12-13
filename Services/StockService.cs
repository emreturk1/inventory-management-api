using InventoryApi.Data;
using InventoryApi.DTOs;
using InventoryApi.Interfaces;
using InventoryApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

namespace InventoryApi.Services;

public class StockService : IStockService
{
    private readonly AppDbContext _context;

    public StockService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<StockOperationResult> MoveAsync(
        StockMovementRequestDto request,
        StockMovementType type)
    {
        if (request.Quantity <= 0)
        {
            return new StockOperationResult(
                null, "Quantity must be greater than zero.");
        }

        if (type != StockMovementType.In &&
            type != StockMovementType.Out)
        {
            return new StockOperationResult(
                null, "Invalid stock movement type.");
        }

        try
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == request.ProductId);

            if (product == null)
            {
                return new StockOperationResult(
                    null, "Product not found.", true);
            }

            if (!product.IsActive)
            {
                return new StockOperationResult(
                    null, "Product is inactive.");
            }

            int previousStock = product.StockQuantity;

            if (type == StockMovementType.Out &&
                request.Quantity > previousStock)
            {
                return new StockOperationResult(
                    null, "Insufficient stock.");
            }

            if (type == StockMovementType.In &&
                request.Quantity > int.MaxValue - previousStock)
            {
                return new StockOperationResult(
                    null, "Maximum stock limit exceeded.");
            }

            int newStock = type == StockMovementType.In
                ? previousStock + request.Quantity
                : previousStock - request.Quantity;

            var now = DateTime.UtcNow;

            product.StockQuantity = newStock;
            product.UpdatedAt = now;

            var movement = new StockMovement
            {
                ProductId = product.Id,
                Type = type,
                Quantity = request.Quantity,
                PreviousStock = previousStock,
                NewStock = newStock,
                Note = request.Note?.Trim(),
                CreatedAt = now
            };

            _context.StockMovements.Add(movement);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            var response = new StockMovementResponseDto
            {
                Id = movement.Id,
                ProductId = product.Id,
                ProductName = product.Name,
                Type = movement.Type.ToString(),
                Quantity = movement.Quantity,
                PreviousStock = movement.PreviousStock,
                NewStock = movement.NewStock,
                Note = movement.Note,
                CreatedAt = movement.CreatedAt
            };

            return new StockOperationResult(response);
        }
        catch (SqliteException ex) when
            (ex.SqliteErrorCode == 5 ||
             ex.SqliteErrorCode == 6)
        {
            return new StockOperationResult(
                null, "Database is busy. Please try again.");
        }
        catch (DbUpdateException ex) when
            (ex.InnerException is SqliteException sqlite &&
             (sqlite.SqliteErrorCode == 5 ||
              sqlite.SqliteErrorCode == 6))
        {
            return new StockOperationResult(
                null, "Database is busy. Please try again.");
        }
    }

    public async Task<List<StockMovementResponseDto>>
        GetMovementsAsync(int? productId = null)
    {
        var query = _context.StockMovements
            .AsNoTracking()
            .AsQueryable();

        if (productId.HasValue)
        {
            query = query.Where(
                m => m.ProductId == productId.Value);
        }

        return await query
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .Select(m => new StockMovementResponseDto
            {
                Id = m.Id,
                ProductId = m.ProductId,
                ProductName = m.Product.Name,
                Type = m.Type == StockMovementType.In
                    ? "In" : "Out",
                Quantity = m.Quantity,
                PreviousStock = m.PreviousStock,
                NewStock = m.NewStock,
                Note = m.Note,
                CreatedAt = m.CreatedAt
            })
            .ToListAsync();
    }
}
