namespace MiniWMS.Domain.Entities;

public class OrderLine
{
    public Guid Id { get; set; }

    // FK only — no navigation properties
    public Guid OrderId { get; set; }
    public Guid ItemId { get; set; }

    public int QuantityOrdered { get; set; }
    public int QuantityPicked { get; set; }
}
