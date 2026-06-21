using System.ComponentModel.DataAnnotations;

namespace MiniWMS.Domain.Entities;

public class Warehouse
{
    public Guid Id { get; set; }

    [MaxLength(255)]
    public string Code { get; set; } = string.Empty;

    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
