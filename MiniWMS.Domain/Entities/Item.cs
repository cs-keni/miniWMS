using System.ComponentModel.DataAnnotations;

namespace MiniWMS.Domain.Entities;

public class Item
{
    public Guid Id { get; set; }

    [MaxLength(255)]
    public string Sku { get; set; } = string.Empty;

    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(255)]
    public string Barcode { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
