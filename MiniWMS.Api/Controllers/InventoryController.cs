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
    private readonly IInventoryOperationsService _ops;

    public InventoryController(MiniWmsDbContext db, IInventoryService inventoryService, IInventoryOperationsService ops)
    {
        _db = db;
        _inventoryService = inventoryService;
        _ops = ops;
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

    [HttpPost("receive")]
    public async Task<IActionResult> Receive([FromBody] ReceiveRequest req)
    {
        if (!await _db.Items.AnyAsync(i => i.Id == req.ItemId))
            return NotFound(ApiErrors.NotFound("ITEM_NOT_FOUND", $"Item '{req.ItemId}' not found."));
        if (!await _db.Locations.AnyAsync(l => l.Id == req.ToLocationId))
            return NotFound(ApiErrors.NotFound("LOCATION_NOT_FOUND", $"Location '{req.ToLocationId}' not found."));

        var result = await _ops.ReceiveAsync(req);
        return StatusCode(result.StatusCode, result.Body);
    }

    [HttpPost("move")]
    public async Task<IActionResult> Move([FromBody] MoveRequest req)
    {
        if (!await _db.Items.AnyAsync(i => i.Id == req.ItemId))
            return NotFound(ApiErrors.NotFound("ITEM_NOT_FOUND", $"Item '{req.ItemId}' not found."));
        if (!await _db.Locations.AnyAsync(l => l.Id == req.FromLocationId))
            return NotFound(ApiErrors.NotFound("LOCATION_NOT_FOUND", $"Source location '{req.FromLocationId}' not found."));
        if (!await _db.Locations.AnyAsync(l => l.Id == req.ToLocationId))
            return NotFound(ApiErrors.NotFound("LOCATION_NOT_FOUND", $"Destination location '{req.ToLocationId}' not found."));

        var result = await _ops.MoveAsync(req);
        return StatusCode(result.StatusCode, result.Body);
    }

    [HttpPost("adjust")]
    public async Task<IActionResult> Adjust([FromBody] AdjustRequest req)
    {
        if (!await _db.Items.AnyAsync(i => i.Id == req.ItemId))
            return NotFound(ApiErrors.NotFound("ITEM_NOT_FOUND", $"Item '{req.ItemId}' not found."));
        if (!await _db.Locations.AnyAsync(l => l.Id == req.LocationId))
            return NotFound(ApiErrors.NotFound("LOCATION_NOT_FOUND", $"Location '{req.LocationId}' not found."));

        var result = await _ops.AdjustAsync(req);
        return StatusCode(result.StatusCode, result.Body);
    }
}
