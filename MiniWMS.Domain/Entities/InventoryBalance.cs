namespace MiniWMS.Domain.Entities;

public class InventoryBalance
{
    public Guid Id { get; set; }

    // FK only — no navigation properties
    public Guid ItemId { get; set; }
    public Guid LocationId { get; set; }

    public int QuantityOnHand { get; set; }

    // Always 0 in Phases 0-4 — reserved for future allocation feature
    public int QuantityReserved { get; set; }

    // Optimistic concurrency — set to Guid.NewGuid() before every SaveChanges
    public Guid ConcurrencyToken { get; set; }
}
