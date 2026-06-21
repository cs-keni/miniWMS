using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Application;
using MiniWMS.Application.Interfaces;
using MiniWMS.Infrastructure.Persistence;

namespace MiniWMS.Api.Controllers;

[ApiController]
[Route("api/pick-tickets")]
public class PickTicketsController : ControllerBase
{
    private readonly MiniWmsDbContext _db;
    private readonly IPickingService _picking;

    public PickTicketsController(MiniWmsDbContext db, IPickingService picking)
    {
        _db = db;
        _picking = picking;
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var ticket = await _db.PickTickets.FindAsync(id);
        if (ticket is null) return NotFound(ApiErrors.NotFound("TICKET_NOT_FOUND", $"Pick ticket '{id}' not found."));
        return Ok(ticket);
    }

    [HttpGet("{id:guid}/lines")]
    public async Task<IActionResult> GetLines(Guid id)
    {
        if (!await _db.PickTickets.AnyAsync(pt => pt.Id == id))
            return NotFound(ApiErrors.NotFound("TICKET_NOT_FOUND", $"Pick ticket '{id}' not found."));
        return Ok(await _db.PickTicketLines.Where(l => l.PickTicketId == id).ToListAsync());
    }

    [HttpPost("scan")]
    public async Task<IActionResult> Scan([FromBody] ScanPickRequest req)
    {
        var result = await _picking.ScanPickAsync(req);
        return StatusCode(result.StatusCode, result.Body);
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> Complete(Guid id)
    {
        var result = await _picking.CompletePickTicketAsync(id);
        return StatusCode(result.StatusCode, result.Body);
    }
}
