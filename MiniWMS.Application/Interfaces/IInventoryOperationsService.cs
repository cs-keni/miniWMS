namespace MiniWMS.Application.Interfaces;

public interface IInventoryOperationsService
{
    Task<OperationResult> ReceiveInventoryAsync(ReceiveRequest request);
    Task<OperationResult> MoveAsync(MoveRequest request);
    Task<OperationResult> AdjustAsync(AdjustRequest request);
}

public record ReceiveRequest(
    Guid OperationId,
    Guid ItemId,
    Guid ToLocationId,
    int Quantity,
    string Reason = "",
    string Notes = "",
    string CreatedBy = "");

public record MoveRequest(
    Guid OperationId,
    Guid ItemId,
    Guid FromLocationId,
    Guid ToLocationId,
    int Quantity,
    string Reason = "",
    string Notes = "",
    string CreatedBy = "");

public record AdjustRequest(
    Guid OperationId,
    Guid ItemId,
    Guid LocationId,
    int QuantityDelta,
    string Reason = "",
    string Notes = "",
    string CreatedBy = "");

public record OperationResult(bool Success, int StatusCode, object? Body = null);
