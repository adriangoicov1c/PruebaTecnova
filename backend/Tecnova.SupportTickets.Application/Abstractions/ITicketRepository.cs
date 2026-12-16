using Tecnova.SupportTickets.Application.Contracts;
using Tecnova.SupportTickets.Domain.Entities;

namespace Tecnova.SupportTickets.Application.Abstractions;

public interface ITicketRepository
{
    Task<PageResult<Ticket>> GetTicketsAsync(TicketListQuery query, CancellationToken cancellationToken);
    Task<Ticket?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Comment>> GetCommentsAsync(Guid ticketId, CancellationToken cancellationToken);
    Task AddTicketAsync(Ticket ticket, CancellationToken cancellationToken);
    Task AddCommentAsync(Comment comment, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
