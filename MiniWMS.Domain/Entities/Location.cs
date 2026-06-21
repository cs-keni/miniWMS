using System.ComponentModel.DataAnnotations;

namespace MiniWMS.Domain.Entities;

public class Location
{
    public Guid Id { get; set; }

    // FK only — no navigation property
    public Guid WarehouseId { get; set; }

    [MaxLength(255)]
    public string Code { get; set; } = string.Empty;

    [MaxLength(255)]
    public string Zone { get; set; } = string.Empty;

    [MaxLength(255)]
    public string Aisle { get; set; } = string.Empty;

    [MaxLength(255)]
    public string Shelf { get; set; } = string.Empty;

    [MaxLength(255)]
    public string Bin { get; set; } = string.Empty;

    public bool IsPickable { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
