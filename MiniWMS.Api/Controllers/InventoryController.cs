using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Application;
using MiniWMS.Application.Interfaces;
using MiniWMS.Infrastructure.Persistence;

namespace MiniWMS.Api.Controllers;

[ApiController]
[Route("api/inventory")]
public class InventoryController : ControllerBase
{
    private readonly MiniWmsDbContext _db;
    private readonly IInventoryService _inventoryService;

    public InventoryController(MiniWmsDbContext db, IInventoryService inventoryService)
    {
        _db = db;
        _inventoryService = inventoryService;
    }

    [HttpGet("items/{itemId:guid}/balances")]
    public async Task<IActionResult> GetByItem(Guid itemId)
    {
        if (!await _db.Items.AnyAsync(i => i.Id == itemId))
            return NotFound(ApiErrors.NotFound("ITEM_NOT_FOUND", $"Item '{itemId}' not found."));

        return Ok(await _inventoryService.GetByItemAsync(itemId));
    }

    [HttpGet("locations/{locationId:guid}/balances")]
    public async Task<IActionResult> GetByLocation(Guid locationId)
    {
        if (!await _db.Locations.AnyAsync(l => l.Id == locationId))
            return NotFound(ApiErrors.NotFound("LOCATION_NOT_FOUND", $"Location '{locationId}' not found."));

        return Ok(await _inventoryService.GetByLocationAsync(locationId));
    }
}
