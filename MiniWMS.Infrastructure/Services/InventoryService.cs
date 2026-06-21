using Microsoft.EntityFrameworkCore;
using MiniWMS.Application.Interfaces;
using MiniWMS.Domain.Entities;
using MiniWMS.Infrastructure.Persistence;

namespace MiniWMS.Infrastructure.Services;

public class InventoryService : IInventoryService
{
    private readonly MiniWmsDbContext _db;

    public InventoryService(MiniWmsDbContext db)
    {
        _db = db;
    }

    public async Task<IEnumerable<InventoryBalance>> GetByItemAsync(Guid itemId) =>
        await _db.InventoryBalances
            .Where(b => b.LocationId == itemId)
            .ToListAsync();

    public async Task<IEnumerable<InventoryBalance>> GetByLocationAsync(Guid locationId) =>
        await _db.InventoryBalances
            .Where(b => b.LocationId == locationId)
            .ToListAsync();
}
