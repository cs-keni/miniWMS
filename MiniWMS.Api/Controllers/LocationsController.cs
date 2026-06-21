using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Application;
using MiniWMS.Domain.Entities;
using MiniWMS.Infrastructure.Persistence;

namespace MiniWMS.Api.Controllers;

[ApiController]
public class LocationsController : ControllerBase
{
    private readonly MiniWmsDbContext _db;

    public LocationsController(MiniWmsDbContext db) => _db = db;

    [HttpPost("api/locations")]
    public async Task<IActionResult> Create([FromBody] CreateLocationRequest req)
    {
        if (!await _db.Warehouses.AnyAsync(w => w.Id == req.WarehouseId))
            return NotFound(ApiErrors.NotFound("WAREHOUSE_NOT_FOUND", $"Warehouse '{req.WarehouseId}' not found."));

        var location = new Location
        {
            Id = Guid.NewGuid(),
            WarehouseId = req.WarehouseId,
            Code = req.Code,
            Zone = req.Zone,
            Aisle = req.Aisle,
            Shelf = req.Shelf,
            Bin = req.Bin,
            IsPickable = req.IsPickable,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Locations.Add(location);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), new { }, location);
    }

    [HttpGet("api/locations")]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.Locations.ToListAsync());

    [HttpGet("api/warehouses/{warehouseId:guid}/locations")]
    public async Task<IActionResult> GetByWarehouse(Guid warehouseId)
    {
        if (!await _db.Warehouses.AnyAsync(w => w.Id == warehouseId))
            return NotFound(ApiErrors.NotFound("WAREHOUSE_NOT_FOUND", $"Warehouse '{warehouseId}' not found."));

        return Ok(await _db.Locations
            .Where(l => l.WarehouseId == warehouseId)
            .ToListAsync());
    }
}

public record CreateLocationRequest(
    Guid WarehouseId,
    string Code,
    string Zone,
    string Aisle,
    string Shelf,
    string Bin,
    bool IsPickable = true);
