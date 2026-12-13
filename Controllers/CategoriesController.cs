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
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _context;

    public CategoriesController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/categories
    [HttpGet]
    public async Task<ActionResult<List<CategoryResponseDto>>> GetAll()
    {
        var categories = await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponseDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                CreatedAt = c.CreatedAt,
                ProductCount = c.Products.Count
            })
            .ToListAsync();

        return Ok(categories);
    }

    // GET: api/categories/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoryResponseDto>> GetById(int id)
    {
        var category = await _context.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryResponseDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                CreatedAt = c.CreatedAt,
                ProductCount = c.Products.Count
            })
            .FirstOrDefaultAsync();

        if (category == null)
        {
            return NotFound(new
            {
                message = "Category not found."
            });
        }

        return Ok(category);
    }

    // POST: api/categories
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<CategoryResponseDto>> Create(
        CategoryRequestDto request)
    {
        var name = request.Name.Trim();

        bool exists = await _context.Categories
            .AnyAsync(c => c.Name == name);

        if (exists)
        {
            return Conflict(new
            {
                message = "Category already exists."
            });
        }

        var category = new Category
        {
            Name = name,
            Description = request.Description?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Categories.Add(category);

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
                message = "Category already exists."
            });
        }

        var response = new CategoryResponseDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            CreatedAt = category.CreatedAt,
            ProductCount = 0
        };

        return CreatedAtAction(
            nameof(GetById),
            new { id = category.Id },
            response
        );
    }

    // PUT: api/categories/1
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id, CategoryRequestDto request)
    {
        var category = await _context.Categories.FindAsync(id);

        if (category == null)
        {
            return NotFound(new
            {
                message = "Category not found."
            });
        }

        var name = request.Name.Trim();

        bool exists = await _context.Categories
            .AnyAsync(c => c.Name == name && c.Id != id);

        if (exists)
        {
            return Conflict(new
            {
                message = "Category name already exists."
            });
        }

        category.Name = name;
        category.Description = request.Description?.Trim();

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
                message = "Category name already exists."
            });
        }

        return NoContent();
    }

    // DELETE: api/categories/1
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _context.Categories.FindAsync(id);

        if (category == null)
        {
            return NotFound(new
            {
                message = "Category not found."
            });
        }

        bool hasProducts = await _context.Products
            .AnyAsync(p => p.CategoryId == id);

        if (hasProducts)
        {
            return Conflict(new
            {
                message = "Cannot delete a category containing products."
            });
        }

        _context.Categories.Remove(category);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when
            (ex.InnerException is SqliteException sqlite &&
             (sqlite.SqliteExtendedErrorCode == 787 ||
              sqlite.SqliteExtendedErrorCode == 1811))
        {
            return Conflict(new
            {
                message = "Cannot delete a category containing products."
            });
        }

        return NoContent();
    }
}
