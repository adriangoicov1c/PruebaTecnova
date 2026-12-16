using System.ComponentModel.DataAnnotations;
using Tecnova.SupportTickets.Domain.Entities;

namespace Tecnova.SupportTickets.Application.Contracts;

public sealed class TicketListQuery
{
    [Range(1, 1_000_000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    [MaxLength(200)]
    public string? Q { get; init; }

    [EnumDataType(typeof(TicketStatus))]
    public TicketStatus? Status { get; init; }

    [EnumDataType(typeof(TicketPriority))]
    public TicketPriority? Priority { get; init; }

    [RegularExpression("^(createdAt|updatedAt|title|priority|status)$")]
    public string SortBy { get; init; } = "createdAt";

    [RegularExpression("^(asc|desc)$")]
    public string SortDirection { get; init; } = "desc";
}
