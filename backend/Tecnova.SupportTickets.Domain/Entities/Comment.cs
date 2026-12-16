namespace Tecnova.SupportTickets.Domain.Entities;

public sealed class Comment
{
    private Comment()
    {
    }

    public Comment(Guid ticketId, string text, string createdBy)
    {
        Id = Guid.NewGuid();
        TicketId = ticketId;
        Text = text;
        CreatedAt = DateTimeOffset.UtcNow;
        CreatedBy = createdBy;
    }

    public Guid Id { get; private set; }
    public Guid TicketId { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public Ticket Ticket { get; private set; } = null!;
}
