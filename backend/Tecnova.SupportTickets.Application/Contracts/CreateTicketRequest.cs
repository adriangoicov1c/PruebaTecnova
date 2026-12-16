using System.ComponentModel.DataAnnotations;
using Tecnova.SupportTickets.Domain.Entities;

namespace Tecnova.SupportTickets.Application.Contracts;

public sealed class CreateTicketRequest
{
    [Required]
    [StringLength(120, MinimumLength = 5)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [StringLength(2000, MinimumLength = 10)]
    public string Description { get; init; } = string.Empty;

    [EnumDataType(typeof(TicketPriority))]
    public TicketPriority Priority { get; init; } = TicketPriority.Medium;
}
