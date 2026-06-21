using Microsoft.EntityFrameworkCore;
using MiniWMS.Application;
using MiniWMS.Application.Interfaces;
using MiniWMS.Domain.Entities;
using MiniWMS.Infrastructure.Persistence;

namespace MiniWMS.Infrastructure.Services;

public class PickingService : IPickingService
{
    private readonly MiniWmsDbContext _db;

    public PickingService(MiniWmsDbContext db) => _db = db;

    public async Task<OperationResult> CreateOrderAsync(CreateOrderRequest req)
    {
        if (await _db.Orders.AnyAsync(o => o.OrderNumber == req.OrderNumber))
            return new OperationResult(false, 409, ApiErrors.Conflict("ORDER_EXISTS",
                $"Order '{req.OrderNumber}' already exists."));

        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = req.OrderNumber,
            CustomerRef = req.CustomerRef,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var lines = req.Lines.Select(l => new OrderLine
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            ItemId = l.ItemId,
            QuantityOrdered = l.Quantity,
            QuantityPicked = 0
        }).ToList();

        _db.Orders.Add(order);
        _db.OrderLines.AddRange(lines);
        await _db.SaveChangesAsync();

        return new OperationResult(true, 201, new { order, lines });
    }

    public async Task<OperationResult> GeneratePickTicketAsync(Guid orderId)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order is null)
            return new OperationResult(false, 404, ApiErrors.NotFound("ORDER_NOT_FOUND",
                $"Order '{orderId}' not found."));

        if (order.Status == OrderStatus.Cancelled)
            return new OperationResult(false, 409, ApiErrors.Conflict("ORDER_CANCELLED",
                "Cannot generate pick ticket for a cancelled order."));

        if (await _db.PickTickets.AnyAsync(pt => pt.OrderId == orderId))
            return new OperationResult(false, 409, ApiErrors.Conflict("TICKET_EXISTS",
                $"A pick ticket already exists for order '{orderId}'."));

        var orderLines = await _db.OrderLines
            .Where(l => l.OrderId == orderId)
            .ToListAsync();

        if (!orderLines.Any())
            return new OperationResult(false, 409, ApiErrors.Conflict("NO_LINES",
                "Order has no lines to pick."));

        // Find best location for each line (most stock available at a pickable location)
        var pickTicket = new PickTicket
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            Status = PickTicketStatus.Open,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var pickLines = new List<PickTicketLine>();
        foreach (var line in orderLines)
        {
            var bestBalance = await _db.InventoryBalances
                .Where(b => b.ItemId == line.ItemId && b.QuantityOnHand >= line.QuantityOrdered)
                .Join(_db.Locations.Where(l => l.IsPickable),
                    b => b.LocationId, l => l.Id,
                    (b, l) => b)
                .OrderByDescending(b => b.QuantityOnHand)
                .FirstOrDefaultAsync();

            pickLines.Add(new PickTicketLine
            {
                Id = Guid.NewGuid(),
                PickTicketId = pickTicket.Id,
                OrderLineId = line.Id,
                ItemId = line.ItemId,
                LocationId = bestBalance?.LocationId ?? Guid.Empty,
                QuantityToPick = line.QuantityOrdered,
                QuantityPicked = 0,
                Status = bestBalance is null ? PickLineStatus.Skipped : PickLineStatus.Pending
            });
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            _db.PickTickets.Add(pickTicket);
            _db.PickTicketLines.AddRange(pickLines);

            order.Status = OrderStatus.Allocated;
            order.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return new OperationResult(true, 201, new { pickTicket, lines = pickLines });
        }
        catch (DbUpdateException)
        {
            return new OperationResult(false, 409, ApiErrors.Conflict("TICKET_EXISTS",
                $"A pick ticket already exists for order '{orderId}'."));
        }
    }

    public async Task<OperationResult> ScanPickAsync(ScanPickRequest req)
    {
        // Idempotency: OperationId reuse → return 409
        if (await _db.InventoryMovements.AnyAsync(m => m.OperationId == req.OperationId))
            return new OperationResult(false, 409, ApiErrors.Conflict("ALREADY_PROCESSED",
                $"Operation '{req.OperationId}' has already been processed."));

        var line = await _db.PickTicketLines.FindAsync(req.PickTicketLineId);
        if (line is null)
            return new OperationResult(false, 404, ApiErrors.NotFound("LINE_NOT_FOUND",
                $"Pick ticket line '{req.PickTicketLineId}' not found."));

        if (line.Status == PickLineStatus.Picked)
            return new OperationResult(false, 409, ApiErrors.Conflict("ALREADY_PICKED",
                "This pick line has already been completed."));

        // Wrong item scanned
        if (line.ItemId != req.ItemId)
            return new OperationResult(false, 409, ApiErrors.Conflict("WRONG_ITEM",
                $"Scanned item '{req.ItemId}' does not match expected item '{line.ItemId}'."));

        // Wrong location
        if (line.LocationId != req.LocationId)
            return new OperationResult(false, 409, ApiErrors.Conflict("WRONG_LOCATION",
                $"Scanned location '{req.LocationId}' does not match expected location '{line.LocationId}'."));

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var balance = await _db.InventoryBalances
                .FirstOrDefaultAsync(b => b.ItemId == req.ItemId && b.LocationId == req.LocationId);

            if (balance is null || balance.QuantityOnHand < req.QuantityPicked)
                return new OperationResult(false, 409, ApiErrors.Conflict("INSUFFICIENT_INVENTORY",
                    $"Insufficient inventory at location. Available: {balance?.QuantityOnHand ?? 0}."));

            balance.QuantityOnHand -= req.QuantityPicked;
            balance.ConcurrencyToken = Guid.NewGuid();

            line.QuantityPicked = req.QuantityPicked;
            line.Status = PickLineStatus.Picked;

            // Update order line picked quantity
            var orderLine = await _db.OrderLines.FindAsync(line.OrderLineId);
            if (orderLine is not null)
                orderLine.QuantityPicked += req.QuantityPicked;

            _db.InventoryMovements.Add(new InventoryMovement
            {
                Id = Guid.NewGuid(),
                OperationId = req.OperationId,
                ItemId = req.ItemId,
                FromLocationId = req.LocationId,
                ToLocationId = null,
                Quantity = req.QuantityPicked,
                MovementType = MovementType.Pick,
                Reason = $"Pick for pick ticket line {req.PickTicketLineId}",
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return new OperationResult(true, 200, line);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new OperationResult(false, 409, ApiErrors.Conflict("CONCURRENCY_CONFLICT",
                "Another operation modified this balance simultaneously. Retry."));
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("unique") == true ||
                                            ex.InnerException?.Message.Contains("duplicate") == true)
        {
            return new OperationResult(false, 409, ApiErrors.Conflict("ALREADY_PROCESSED",
                $"Operation '{req.OperationId}' has already been processed."));
        }
    }

    public async Task<OperationResult> CompletePickTicketAsync(Guid pickTicketId)
    {
        var ticket = await _db.PickTickets.FindAsync(pickTicketId);
        if (ticket is null)
            return new OperationResult(false, 404, ApiErrors.NotFound("TICKET_NOT_FOUND",
                $"Pick ticket '{pickTicketId}' not found."));

        if (ticket.Status == PickTicketStatus.Completed)
            return new OperationResult(false, 409, ApiErrors.Conflict("ALREADY_COMPLETED",
                "Pick ticket is already completed."));

        var pendingLines = await _db.PickTicketLines
            .CountAsync(l => l.PickTicketId == pickTicketId && l.Status == PickLineStatus.Pending);

        if (pendingLines > 0)
            return new OperationResult(false, 409, ApiErrors.Conflict("LINES_PENDING",
                $"{pendingLines} pick line(s) are still pending."));

        ticket.Status = PickTicketStatus.Completed;
        ticket.UpdatedAt = DateTime.UtcNow;

        var order = await _db.Orders.FindAsync(ticket.OrderId);
        if (order is not null)
        {
            order.Status = OrderStatus.Picked;
            order.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();

        return new OperationResult(true, 200, ticket);
    }
}
