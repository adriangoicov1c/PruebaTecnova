using Tecnova.SupportTickets.Domain.Entities;

namespace Tecnova.SupportTickets.Application.Contracts;

public sealed record TicketDto(
    Guid Id,
    string Title,
    string Description,
    TicketPriority Priority,
    TicketStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string CreatedBy);
