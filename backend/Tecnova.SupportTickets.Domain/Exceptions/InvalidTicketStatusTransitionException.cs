using Tecnova.SupportTickets.Domain.Entities;

namespace Tecnova.SupportTickets.Domain.Exceptions;

public sealed class InvalidTicketStatusTransitionException : Exception
{
    public InvalidTicketStatusTransitionException(TicketStatus currentStatus, TicketStatus requestedStatus)
        : base($"Cannot change ticket status from {currentStatus} to {requestedStatus}.")
    {
    }
}
