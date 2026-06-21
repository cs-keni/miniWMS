using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Application;
using MiniWMS.Application.Interfaces;
using MiniWMS.Infrastructure.Persistence;

namespace MiniWMS.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly MiniWmsDbContext _db;
    private readonly IPickingService _picking;

    public OrdersController(MiniWmsDbContext db, IPickingService picking)
    {
        _db = db;
        _picking = picking;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest req)
    {
        foreach (var line in req.Lines)
        {
            if (!await _db.Items.AnyAsync(i => i.Id == line.ItemId))
                return NotFound(ApiErrors.NotFound("ITEM_NOT_FOUND", $"Item '{line.ItemId}' not found."));
            if (line.Quantity <= 0)
                return UnprocessableEntity(ApiErrors.Validation("INVALID_QUANTITY",
                    "Quantity must be greater than zero.", new[] { $"ItemId {line.ItemId}: quantity {line.Quantity}" }));
        }

        var result = await _picking.CreateOrderAsync(req);
        return StatusCode(result.StatusCode, result.Body);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.Orders.ToListAsync());

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order is null) return NotFound(ApiErrors.NotFound("ORDER_NOT_FOUND", $"Order '{id}' not found."));
        return Ok(order);
    }

    [HttpGet("{id:guid}/lines")]
    public async Task<IActionResult> GetLines(Guid id)
    {
        if (!await _db.Orders.AnyAsync(o => o.Id == id))
            return NotFound(ApiErrors.NotFound("ORDER_NOT_FOUND", $"Order '{id}' not found."));
        return Ok(await _db.OrderLines.Where(l => l.OrderId == id).ToListAsync());
    }

    [HttpPost("{id:guid}/pick-ticket")]
    public async Task<IActionResult> GeneratePickTicket(Guid id)
    {
        var result = await _picking.GeneratePickTicketAsync(id);
        return StatusCode(result.StatusCode, result.Body);
    }
}
