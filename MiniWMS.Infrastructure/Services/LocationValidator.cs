using Microsoft.EntityFrameworkCore;
using MiniWMS.Application.Interfaces;
using MiniWMS.Infrastructure.Persistence;

namespace MiniWMS.Infrastructure.Services;

public class LocationValidator : ILocationValidator
{
    private readonly MiniWmsDbContext _db;

    public LocationValidator(MiniWmsDbContext db) => _db = db;

    public async Task<bool> IsValidAsync(Guid locationId) =>
        await _db.Locations.AnyAsync(l => l.Id == locationId);
}
