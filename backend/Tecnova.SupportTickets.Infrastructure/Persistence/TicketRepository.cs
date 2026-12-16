using Microsoft.EntityFrameworkCore;
using Tecnova.SupportTickets.Application.Abstractions;
using Tecnova.SupportTickets.Application.Contracts;
using Tecnova.SupportTickets.Domain.Entities;

namespace Tecnova.SupportTickets.Infrastructure.Persistence;

public sealed class TicketRepository(SupportTicketsDbContext dbContext) : ITicketRepository
{
    public async Task<PageResult<Ticket>> GetTicketsAsync(
        TicketListQuery query,
        CancellationToken cancellationToken)
    {
        var tickets = dbContext.Tickets.AsNoTracking();

        if (query.Status.HasValue)
        {
            tickets = tickets.Where(ticket => ticket.Status == query.Status.Value);
        }

        if (query.Priority.HasValue)
        {
            tickets = tickets.Where(ticket => ticket.Priority == query.Priority.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var search = query.Q.Trim();
            tickets = tickets.Where(ticket => ticket.Title.Contains(search) || ticket.Description.Contains(search));
        }

        var totalCount = await tickets.CountAsync(cancellationToken);
        var descending = string.Equals(query.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        var ordered = (query.SortBy.ToLowerInvariant(), descending) switch
        {
            ("updatedat", false) => tickets.OrderBy(ticket => ticket.UpdatedAt),
            ("updatedat", true) => tickets.OrderByDescending(ticket => ticket.UpdatedAt),
            ("title", false) => tickets.OrderBy(ticket => ticket.Title),
            ("title", true) => tickets.OrderByDescending(ticket => ticket.Title),
            ("priority", false) => tickets.OrderBy(ticket => ticket.Priority),
            ("priority", true) => tickets.OrderByDescending(ticket => ticket.Priority),
            ("status", false) => tickets.OrderBy(ticket => ticket.Status),
            ("status", true) => tickets.OrderByDescending(ticket => ticket.Status),
            ("createdat", false) => tickets.OrderBy(ticket => ticket.CreatedAt),
            _ => tickets.OrderByDescending(ticket => ticket.CreatedAt)
        };

        ordered = descending
            ? ordered.ThenByDescending(ticket => ticket.Id)
            : ordered.ThenBy(ticket => ticket.Id);

        var items = await ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PageResult<Ticket>(items, totalCount, query.Page, query.PageSize);
    }

    public Task<Ticket?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Tickets.SingleOrDefaultAsync(ticket => ticket.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Comment>> GetCommentsAsync(Guid ticketId, CancellationToken cancellationToken) =>
        await dbContext.Comments
            .AsNoTracking()
            .Where(comment => comment.TicketId == ticketId)
            .OrderBy(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .ToListAsync(cancellationToken);

    public Task AddTicketAsync(Ticket ticket, CancellationToken cancellationToken) =>
        dbContext.Tickets.AddAsync(ticket, cancellationToken).AsTask();

    public Task AddCommentAsync(Comment comment, CancellationToken cancellationToken) =>
        dbContext.Comments.AddAsync(comment, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
