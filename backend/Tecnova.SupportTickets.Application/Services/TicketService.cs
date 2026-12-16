using Tecnova.SupportTickets.Application.Abstractions;
using Tecnova.SupportTickets.Application.Contracts;
using Tecnova.SupportTickets.Application.Exceptions;
using Tecnova.SupportTickets.Domain.Entities;

namespace Tecnova.SupportTickets.Application.Services;

public sealed class TicketService(ITicketRepository repository)
{
    public async Task<PageResult<TicketDto>> GetTicketsAsync(
        TicketListQuery query,
        CancellationToken cancellationToken)
    {
        var result = await repository.GetTicketsAsync(query, cancellationToken);
        return new PageResult<TicketDto>(
            result.Items.Select(ToDto).ToList(),
            result.TotalCount,
            result.Page,
            result.PageSize);
    }

    public async Task<TicketDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var ticket = await GetTicketOrThrowAsync(id, cancellationToken);
        return ToDto(ticket);
    }

    public async Task<TicketDto> CreateAsync(
        CreateTicketRequest request,
        string createdBy,
        CancellationToken cancellationToken)
    {
        var ticket = new Ticket(request.Title, request.Description, request.Priority, createdBy.Trim());
        await repository.AddTicketAsync(ticket, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToDto(ticket);
    }

    public async Task<TicketDto> UpdateAsync(
        Guid id,
        UpdateTicketRequest request,
        CancellationToken cancellationToken)
    {
        var ticket = await GetTicketOrThrowAsync(id, cancellationToken);
        ticket.Update(request.Title, request.Description, request.Priority);
        await repository.SaveChangesAsync(cancellationToken);
        return ToDto(ticket);
    }

    public async Task<TicketDto> ChangeStatusAsync(
        Guid id,
        ChangeTicketStatusRequest request,
        CancellationToken cancellationToken)
    {
        var ticket = await GetTicketOrThrowAsync(id, cancellationToken);
        ticket.ChangeStatus(request.Status);
        await repository.SaveChangesAsync(cancellationToken);
        return ToDto(ticket);
    }

    public async Task<CommentDto> AddCommentAsync(
        Guid ticketId,
        CreateCommentRequest request,
        string createdBy,
        CancellationToken cancellationToken)
    {
        _ = await GetTicketOrThrowAsync(ticketId, cancellationToken);
        var comment = new Comment(ticketId, request.Text, createdBy.Trim());
        await repository.AddCommentAsync(comment, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToDto(comment);
    }

    public async Task<IReadOnlyList<CommentDto>> GetCommentsAsync(
        Guid ticketId,
        CancellationToken cancellationToken)
    {
        _ = await GetTicketOrThrowAsync(ticketId, cancellationToken);
        var comments = await repository.GetCommentsAsync(ticketId, cancellationToken);
        return comments.Select(ToDto).ToList();
    }

    private async Task<Ticket> GetTicketOrThrowAsync(Guid id, CancellationToken cancellationToken)
    {
        return await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Ticket '{id}' was not found.");
    }

    private static TicketDto ToDto(Ticket ticket) =>
        new(
            ticket.Id,
            ticket.Title,
            ticket.Description,
            ticket.Priority,
            ticket.Status,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            ticket.CreatedBy);

    private static CommentDto ToDto(Comment comment) =>
        new(
            comment.Id,
            comment.TicketId,
            comment.Text,
            comment.CreatedAt,
            comment.CreatedBy);
}
