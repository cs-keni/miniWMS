using System.ComponentModel.DataAnnotations;

namespace MiniWMS.Domain.Entities;

public class InventoryMovement
{
    public Guid Id { get; set; }

    // Idempotency key — unique per operation
    public Guid OperationId { get; set; }

    // FK only — no navigation properties
    public Guid ItemId { get; set; }
    public Guid? FromLocationId { get; set; }
    public Guid? ToLocationId { get; set; }

    public int Quantity { get; set; }

    public MovementType MovementType { get; set; }

    [MaxLength(255)]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(255)]
    public string Notes { get; set; } = string.Empty;

    [MaxLength(255)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
