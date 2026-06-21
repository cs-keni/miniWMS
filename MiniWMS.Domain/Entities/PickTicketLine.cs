namespace MiniWMS.Domain.Entities;

public class PickTicketLine
{
    public Guid Id { get; set; }

    // FK only — no navigation properties
    public Guid PickTicketId { get; set; }
    public Guid OrderLineId { get; set; }
    public Guid ItemId { get; set; }
    public Guid LocationId { get; set; }

    public int QuantityToPick { get; set; }
    public int QuantityPicked { get; set; }

    public PickLineStatus Status { get; set; } = PickLineStatus.Pending;
}

public enum PickLineStatus
{
    Pending,
    Picked,
    Skipped
}
