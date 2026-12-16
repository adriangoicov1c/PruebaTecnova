using System.ComponentModel.DataAnnotations;
using Tecnova.SupportTickets.Domain.Entities;

namespace Tecnova.SupportTickets.Application.Contracts;

public sealed class ChangeTicketStatusRequest
{
    [EnumDataType(typeof(TicketStatus))]
    public TicketStatus Status { get; init; }
}
