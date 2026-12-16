using Tecnova.SupportTickets.Domain.Exceptions;

namespace Tecnova.SupportTickets.Domain.Entities;

public sealed class Ticket
{
    private Ticket()
    {
    }

    public Ticket(string title, string description, TicketPriority priority, string createdBy)
    {
        Id = Guid.NewGuid();
        Title = title;
        Description = description;
        Priority = priority;
        Status = TicketStatus.Open;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
        CreatedBy = createdBy;
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public TicketPriority Priority { get; private set; }
    public TicketStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public ICollection<Comment> Comments { get; private set; } = new List<Comment>();

    public void Update(string title, string description, TicketPriority priority)
    {
        Title = title;
        Description = description;
        Priority = priority;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ChangeStatus(TicketStatus status)
    {
        if (status == Status)
        {
            return;
        }

        var isAllowed = Status switch
        {
            TicketStatus.Open => status == TicketStatus.InProgress,
            TicketStatus.InProgress => status == TicketStatus.Resolved,
            TicketStatus.Resolved => status == TicketStatus.Closed,
            TicketStatus.Closed => false,
            _ => false
        };

        if (!isAllowed)
        {
            throw new InvalidTicketStatusTransitionException(Status, status);
        }

        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
