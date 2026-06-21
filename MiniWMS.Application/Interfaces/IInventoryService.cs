using MiniWMS.Domain.Entities;

namespace MiniWMS.Application.Interfaces;

public interface IInventoryService
{
    Task<IEnumerable<InventoryBalance>> GetByItemAsync(Guid itemId);
    Task<IEnumerable<InventoryBalance>> GetByLocationAsync(Guid locationId);
}
