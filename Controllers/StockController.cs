using InventoryApi.DTOs;
using InventoryApi.Interfaces;
using InventoryApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace InventoryApi.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Staff")]
[Route("api/[controller]")]
public class StockController : ControllerBase
{
    private readonly IStockService _stockService;

    public StockController(IStockService stockService)
    {
        _stockService = stockService;
    }

    // POST: api/stock/in
    [HttpPost("in")]
    public async Task<IActionResult> StockIn(
        StockMovementRequestDto request)
    {
        var result = await _stockService.MoveAsync(
            request, StockMovementType.In);

        return HandleResult(result);
    }

    // POST: api/stock/out
    [HttpPost("out")]
    public async Task<IActionResult> StockOut(
        StockMovementRequestDto request)
    {
        var result = await _stockService.MoveAsync(
            request, StockMovementType.Out);

        return HandleResult(result);
    }

    // GET: api/stock/movements
    [HttpGet("movements")]
    public async Task<IActionResult> GetMovements()
    {
        var movements =
            await _stockService.GetMovementsAsync();

        return Ok(movements);
    }

    // GET: api/stock/movements/1
    [HttpGet("movements/{productId:int}")]
    public async Task<IActionResult> GetProductMovements(
        int productId)
    {
        var movements =
            await _stockService.GetMovementsAsync(productId);

        return Ok(movements);
    }

    private IActionResult HandleResult(
        StockOperationResult result)
    {
        if (result.NotFound)
        {
            return NotFound(new
            {
                message = result.Error
            });
        }

        if (result.Error == "Database is busy. Please try again.")
        {
            return StatusCode(503, new
            {
                message = result.Error
            });
        }

        if (result.Error != null)
        {
            return Conflict(new
            {
                message = result.Error
            });
        }

        return Ok(result.Movement);
    }
}
