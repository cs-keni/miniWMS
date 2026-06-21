using System.ComponentModel.DataAnnotations;

namespace MiniWMS.Domain.Entities;

public class PickTicket
{
    public Guid Id { get; set; }

    // FK only — no navigation properties
    public Guid OrderId { get; set; }

    public PickTicketStatus Status { get; set; } = PickTicketStatus.Open;

    [MaxLength(255)]
    public string AssignedTo { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public enum PickTicketStatus
{
    Open,
    InProgress,
    Completed,
    Cancelled
}
