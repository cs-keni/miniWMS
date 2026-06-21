using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Application;
using MiniWMS.Domain.Entities;
using MiniWMS.Infrastructure.Persistence;

namespace MiniWMS.Api.Controllers;

[ApiController]
[Route("api/items")]
public class ItemsController : ControllerBase
{
    private readonly MiniWmsDbContext _db;

    public ItemsController(MiniWmsDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateItemRequest req)
    {
        if (await _db.Items.AnyAsync(i => i.Sku == req.Sku))
            return Conflict(ApiErrors.Conflict("SKU_EXISTS", $"Item with SKU '{req.Sku}' already exists."));

        if (await _db.Items.AnyAsync(i => i.Barcode == req.Barcode))
            return Conflict(ApiErrors.Conflict("BARCODE_EXISTS", $"Item with barcode '{req.Barcode}' already exists."));

        var item = new Item
        {
            Id = Guid.NewGuid(),
            Sku = req.Sku,
            Name = req.Name,
            Barcode = req.Barcode,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Items.Add(item);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.Items.ToListAsync());

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var item = await _db.Items.FindAsync(id);
        if (item is null) return NotFound(ApiErrors.NotFound("ITEM_NOT_FOUND", $"Item '{id}' not found."));
        return Ok(item);
    }

    [HttpGet("by-sku/{sku}")]
    public async Task<IActionResult> GetBySku(string sku)
    {
        var item = await _db.Items.FirstOrDefaultAsync(i => i.Sku == sku);
        if (item is null) return NotFound(ApiErrors.NotFound("ITEM_NOT_FOUND", $"Item with SKU '{sku}' not found."));
        return Ok(item);
    }

    [HttpGet("by-barcode/{barcode}")]
    public async Task<IActionResult> GetByBarcode(string barcode)
    {
        var item = await _db.Items.FirstOrDefaultAsync(i => i.Barcode == barcode);
        if (item is null) return NotFound(ApiErrors.NotFound("ITEM_NOT_FOUND", $"Item with barcode '{barcode}' not found."));
        return Ok(item);
    }
}

public record CreateItemRequest(string Sku, string Name, string Barcode);
