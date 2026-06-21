namespace MiniWMS.Application.Interfaces;

public interface ILocationValidator
{
    Task<bool> IsValidAsync(Guid locationId);
}
