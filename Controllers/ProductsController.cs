using InventoryApi.Data;
using InventoryApi.DTOs;
using InventoryApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Authorization;


namespace InventoryApi.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Staff")]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ProductsController(AppDbContext context)
    {
        _context = context;
    }

    // Map products to response DTOs
    private IQueryable<ProductResponseDto> ProductQuery()
    {
        return _context.Products
            .AsNoTracking()
            .Select(p => new ProductResponseDto
            {
                Id = p.Id,
                Name = p.Name,
                SKU = p.SKU,
                Description = p.Description,
                UnitPriceInCents = p.UnitPriceInCents,
                StockQuantity = p.StockQuantity,
                MinimumStockLevel = p.MinimumStockLevel,
                IsLowStock = p.StockQuantity <= p.MinimumStockLevel,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                CategoryId = p.CategoryId,
                CategoryName = p.Category.Name
            });
    }

        // GET: api/products
    [HttpGet]
    public async Task<ActionResult<PagedResponseDto<ProductResponseDto>>>
        GetAll([FromQuery] ProductQueryDto request)
    {
        var query = ProductQuery();

        // Search
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim()
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");

            var pattern = $"%{search}%";

            query = query.Where(p =>
                EF.Functions.Like(p.Name, pattern, "\\") ||
                EF.Functions.Like(p.SKU, pattern, "\\") ||
                EF.Functions.Like(p.CategoryName, pattern, "\\") ||
                (p.Description != null &&
                 EF.Functions.Like(p.Description, pattern, "\\"))
            );
        }

        // Category filter
        if (request.CategoryId.HasValue)
        {
            query = query.Where(p =>
                p.CategoryId == request.CategoryId.Value);
        }

        // Validate price range
        if (request.MinPrice.HasValue &&
            request.MaxPrice.HasValue &&
            request.MinPrice.Value > request.MaxPrice.Value)
        {
            return BadRequest(new
            {
                message = "Minimum price cannot exceed maximum price."
            });
        }

        // Minimum price filter
        if (request.MinPrice.HasValue)
        {
            query = query.Where(p =>
                p.UnitPriceInCents >= request.MinPrice.Value);
        }

        // Maximum price filter
        if (request.MaxPrice.HasValue)
        {
            query = query.Where(p =>
                p.UnitPriceInCents <= request.MaxPrice.Value);
        }

        // Active status filter
        if (request.IsActive.HasValue)
        {
            query = query.Where(p =>
                p.IsActive == request.IsActive.Value);
        }

        // Low stock filter
        if (request.LowStock.HasValue)
        {
            query = query.Where(p =>
                p.IsLowStock == request.LowStock.Value);
        }

        // Total matching products
        int totalCount = await query.CountAsync();

        // Sorting
        var orderedQuery = request.SortBy switch
        {
            "price" => request.Descending
                ? query.OrderByDescending(p => p.UnitPriceInCents)
                : query.OrderBy(p => p.UnitPriceInCents),

            "stock" => request.Descending
                ? query.OrderByDescending(p => p.StockQuantity)
                : query.OrderBy(p => p.StockQuantity),

            "date" => request.Descending
                ? query.OrderByDescending(p => p.CreatedAt)
                : query.OrderBy(p => p.CreatedAt),

            _ => request.Descending
                ? query.OrderByDescending(p => p.Name)
                : query.OrderBy(p => p.Name)
        };

        // Pagination
        var products = await orderedQuery
            .ThenBy(p => p.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();

        // Create paginated response
        var response =
            new PagedResponseDto<ProductResponseDto>
            {
                Items = products,
                Page = request.Page,
                PageSize = request.PageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(
                    totalCount / (double)request.PageSize)
            };

        return Ok(response);
    }

    // GET: api/products/low-stock
[HttpGet("low-stock")]
public async Task<ActionResult<List<ProductResponseDto>>> GetLowStock()
{
    var products = await ProductQuery()
        .Where(p => p.IsActive && p.IsLowStock)
        .OrderBy(p => p.StockQuantity)
        .ToListAsync();

    return Ok(products);
}


    // GET: api/products/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponseDto>> GetById(int id)
    {
        var product = await ProductQuery()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            return NotFound(new
            {
                message = "Product not found."
            });
        }

        return Ok(product);
    }

    // POST: api/products
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<ProductResponseDto>> Create(
        ProductRequestDto request)
    {
        var sku = request.SKU.Trim().ToUpperInvariant();

        bool skuExists = await _context.Products
            .AnyAsync(p => p.SKU == sku);

        if (skuExists)
        {
            return Conflict(new
            {
                message = "A product with this SKU already exists."
            });
        }

        bool categoryExists = await _context.Categories
            .AnyAsync(c => c.Id == request.CategoryId);

        if (!categoryExists)
        {
            return BadRequest(new
            {
                message = "Invalid category ID."
            });
        }

        var product = new Product
        {
            Name = request.Name.Trim(),
            SKU = sku,
            Description = request.Description?.Trim(),
            UnitPriceInCents = request.UnitPriceInCents,
            StockQuantity = 0,
            MinimumStockLevel = request.MinimumStockLevel,
            IsActive = request.IsActive,
            CategoryId = request.CategoryId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Products.Add(product);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when
            (ex.InnerException is SqliteException sqlite &&
             sqlite.SqliteExtendedErrorCode == 2067)
        {
            return Conflict(new
            {
                message = "A product with this SKU already exists."
            });
        }
        catch (DbUpdateException ex) when
            (ex.InnerException is SqliteException sqlite &&
             sqlite.SqliteExtendedErrorCode == 787)
        {
            return Conflict(new
            {
                message = "The selected category no longer exists."
            });
        }

        var response = await ProductQuery()
            .FirstAsync(p => p.Id == product.Id);

        return CreatedAtAction(
            nameof(GetById),
            new { id = product.Id },
            response
        );
    }

    // PUT: api/products/1
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id, ProductRequestDto request)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
        {
            return NotFound(new
            {
                message = "Product not found."
            });
        }

        var sku = request.SKU.Trim().ToUpperInvariant();

        bool skuExists = await _context.Products
            .AnyAsync(p => p.SKU == sku && p.Id != id);

        if (skuExists)
        {
            return Conflict(new
            {
                message = "A product with this SKU already exists."
            });
        }

        bool categoryExists = await _context.Categories
            .AnyAsync(c => c.Id == request.CategoryId);

        if (!categoryExists)
        {
            return BadRequest(new
            {
                message = "Invalid category ID."
            });
        }

        product.Name = request.Name.Trim();
        product.SKU = sku;
        product.Description = request.Description?.Trim();
        product.UnitPriceInCents = request.UnitPriceInCents;
        product.MinimumStockLevel = request.MinimumStockLevel;
        product.IsActive = request.IsActive;
        product.CategoryId = request.CategoryId;
        product.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when
            (ex.InnerException is SqliteException sqlite &&
             sqlite.SqliteExtendedErrorCode == 2067)
        {
            return Conflict(new
            {
                message = "A product with this SKU already exists."
            });
        }
        catch (DbUpdateException ex) when
            (ex.InnerException is SqliteException sqlite &&
             sqlite.SqliteExtendedErrorCode == 787)
        {
            return Conflict(new
            {
                message = "The selected category no longer exists."
            });
        }

        return NoContent();
    }

    // DELETE: api/products/1
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        int deleted = await _context.Products
            .Where(p => p.Id == id &&
                        p.StockQuantity == 0 &&
                        !_context.StockMovements.Any(
                            m => m.ProductId == p.Id))
            .ExecuteDeleteAsync();

        if (deleted == 1)
        {
            return NoContent();
        }

        bool exists = await _context.Products
            .AnyAsync(p => p.Id == id);

        if (!exists)
        {
            return NotFound(new
            {
                message = "Product not found."
            });
        }

        return Conflict(new
        {
            message = "Cannot delete a product with stock or movement history."
        });
    }

}
