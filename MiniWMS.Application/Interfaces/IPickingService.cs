namespace MiniWMS.Application.Interfaces;

public interface IPickingService
{
    Task<OperationResult> CreateOrderAsync(CreateOrderRequest request);
    Task<OperationResult> GeneratePickTicketAsync(Guid orderId);
    Task<OperationResult> ScanPickAsync(ScanPickRequest request);
    Task<OperationResult> CompletePickTicketAsync(Guid pickTicketId);
}

public record CreateOrderRequest(
    string OrderNumber,
    string CustomerRef,
    IEnumerable<OrderLineRequest> Lines);

public record OrderLineRequest(Guid ItemId, int Quantity);

public record ScanPickRequest(
    Guid OperationId,
    Guid PickTicketLineId,
    Guid ItemId,
    Guid LocationId,
    int QuantityPicked);
