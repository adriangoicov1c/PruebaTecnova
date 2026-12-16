namespace Tecnova.SupportTickets.Application.Contracts;

public sealed record CommentDto(
    Guid Id,
    Guid TicketId,
    string Text,
    DateTimeOffset CreatedAt,
    string CreatedBy);
