using Microsoft.EntityFrameworkCore;
using MiniWMS.Application;
using MiniWMS.Application.Interfaces;
using MiniWMS.Domain.Entities;
using MiniWMS.Infrastructure.Persistence;

namespace MiniWMS.Infrastructure.Services;

public class InventoryOperationsService : IInventoryOperationsService
{
    private readonly MiniWmsDbContext _db;
    private readonly ILocationValidator _locationValidator;

    public InventoryOperationsService(MiniWmsDbContext db, ILocationValidator locationValidator)
    {
        _db = db;
        _locationValidator = locationValidator;
    }

    public async Task<OperationResult> ReceiveAsync(ReceiveRequest req)
    {
        // Idempotency: pre-check BEFORE any mutation
        if (await _db.InventoryMovements.AnyAsync(m => m.OperationId == req.OperationId))
            return new OperationResult(false, 409, ApiErrors.Conflict("ALREADY_PROCESSED",
                $"Operation '{req.OperationId}' has already been processed."));

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var balance = await _db.InventoryBalances
                .FirstOrDefaultAsync(b => b.ItemId == req.ItemId && b.LocationId == req.ToLocationId);

            if (balance is null)
            {
                balance = new InventoryBalance
                {
                    Id = Guid.NewGuid(),
                    ItemId = req.ItemId,
                    LocationId = req.ToLocationId,
                    QuantityOnHand = req.Quantity,
                    QuantityReserved = 0,
                    ConcurrencyToken = Guid.NewGuid()
                };
                _db.InventoryBalances.Add(balance);
            }
            else
            {
                balance.QuantityOnHand += req.Quantity;
                balance.ConcurrencyToken = Guid.NewGuid();
            }

            _db.InventoryMovements.Add(new InventoryMovement
            {
                Id = Guid.NewGuid(),
                OperationId = req.OperationId,
                ItemId = req.ItemId,
                FromLocationId = null,
                ToLocationId = req.ToLocationId,
                Quantity = req.Quantity,
                MovementType = MovementType.Receive,
                Reason = req.Reason,
                Notes = req.Notes,
                CreatedBy = req.CreatedBy,
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return new OperationResult(true, 200, balance);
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

    public async Task<OperationResult> MoveAsync(MoveRequest req)
    {
        if (await _db.InventoryMovements.AnyAsync(m => m.OperationId == req.OperationId))
            return new OperationResult(false, 409, ApiErrors.Conflict("ALREADY_PROCESSED",
                $"Operation '{req.OperationId}' has already been processed."));

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var source = await _db.InventoryBalances
                .FirstOrDefaultAsync(b => b.ItemId == req.ItemId && b.LocationId == req.FromLocationId);

            if (source is null || source.QuantityOnHand < req.Quantity)
                return new OperationResult(false, 409, ApiErrors.Conflict("INSUFFICIENT_INVENTORY",
                    $"Insufficient inventory at source location. Available: {source?.QuantityOnHand ?? 0}, requested: {req.Quantity}."));

            // Decrement source first
            source.QuantityOnHand -= req.Quantity;
            source.ConcurrencyToken = Guid.NewGuid();

            // Upsert destination
            var dest = await _db.InventoryBalances
                .FirstOrDefaultAsync(b => b.ItemId == req.ItemId && b.LocationId == req.ToLocationId);

            if (dest is null)
            {
                dest = new InventoryBalance
                {
                    Id = Guid.NewGuid(),
                    ItemId = req.ItemId,
                    LocationId = req.ToLocationId,
                    QuantityOnHand = req.Quantity,
                    QuantityReserved = 0,
                    ConcurrencyToken = Guid.NewGuid()
                };
                _db.InventoryBalances.Add(dest);
            }
            else
            {
                dest.QuantityOnHand += req.Quantity;
                dest.ConcurrencyToken = Guid.NewGuid();
            }

            _db.InventoryMovements.Add(new InventoryMovement
            {
                Id = Guid.NewGuid(),
                OperationId = req.OperationId,
                ItemId = req.ItemId,
                FromLocationId = req.FromLocationId,
                ToLocationId = req.ToLocationId,
                Quantity = req.Quantity,
                MovementType = MovementType.Move,
                Reason = req.Reason,
                Notes = req.Notes,
                CreatedBy = req.CreatedBy,
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return new OperationResult(true, 200, new { source, destination = dest });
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

    public async Task<OperationResult> AdjustAsync(AdjustRequest req)
    {
        if (await _db.InventoryMovements.AnyAsync(m => m.OperationId == req.OperationId))
            return new OperationResult(false, 409, ApiErrors.Conflict("ALREADY_PROCESSED",
                $"Operation '{req.OperationId}' has already been processed."));

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var balance = await _db.InventoryBalances
                .FirstOrDefaultAsync(b => b.ItemId == req.ItemId && b.LocationId == req.LocationId);

            var newQty = (balance?.QuantityOnHand ?? 0) + req.QuantityDelta;
            if (newQty < 0)
                return new OperationResult(false, 409, ApiErrors.Conflict("INSUFFICIENT_INVENTORY",
                    $"Adjustment would result in negative inventory ({newQty})."));

            if (balance is null)
            {
                balance = new InventoryBalance
                {
                    Id = Guid.NewGuid(),
                    ItemId = req.ItemId,
                    LocationId = req.LocationId,
                    QuantityOnHand = newQty,
                    QuantityReserved = 0,
                    ConcurrencyToken = Guid.NewGuid()
                };
                _db.InventoryBalances.Add(balance);
            }
            else
            {
                balance.QuantityOnHand = newQty;
                balance.ConcurrencyToken = Guid.NewGuid();
            }

            var movementType = req.QuantityDelta >= 0 ? MovementType.Adjust : MovementType.Adjust;
            _db.InventoryMovements.Add(new InventoryMovement
            {
                Id = Guid.NewGuid(),
                OperationId = req.OperationId,
                ItemId = req.ItemId,
                FromLocationId = req.QuantityDelta < 0 ? req.LocationId : null,
                ToLocationId = req.QuantityDelta >= 0 ? req.LocationId : null,
                Quantity = Math.Abs(req.QuantityDelta),
                MovementType = movementType,
                Reason = req.Reason,
                Notes = req.Notes,
                CreatedBy = req.CreatedBy,
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return new OperationResult(true, 200, balance);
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
}
