using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Application;
using MiniWMS.Domain.Entities;
using MiniWMS.Infrastructure.Persistence;

namespace MiniWMS.Api.Controllers;

[ApiController]
[Route("api/warehouses")]
public class WarehousesController : ControllerBase
{
    private readonly MiniWmsDbContext _db;

    public WarehousesController(MiniWmsDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateWarehouseRequest req)
    {
        if (await _db.Warehouses.AnyAsync(w => w.Code == req.Code))
            return Conflict(ApiErrors.Conflict("CODE_EXISTS", $"Warehouse with code '{req.Code}' already exists."));

        var warehouse = new Warehouse
        {
            Id = Guid.NewGuid(),
            Code = req.Code,
            Name = req.Name,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Warehouses.Add(warehouse);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), new { }, warehouse);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.Warehouses.ToListAsync());
}

public record CreateWarehouseRequest(string Code, string Name);
