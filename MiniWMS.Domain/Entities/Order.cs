using System.ComponentModel.DataAnnotations;

namespace MiniWMS.Domain.Entities;

public class Order
{
    public Guid Id { get; set; }

    [MaxLength(255)]
    public string OrderNumber { get; set; } = string.Empty;

    [MaxLength(255)]
    public string CustomerRef { get; set; } = string.Empty;

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public enum OrderStatus
{
    Pending,
    Allocated,
    Picking,
    Picked,
    Shipped,
    Cancelled
}
