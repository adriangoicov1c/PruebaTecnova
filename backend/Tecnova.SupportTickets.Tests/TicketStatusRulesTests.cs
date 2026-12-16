using Tecnova.SupportTickets.Domain.Entities;
using Tecnova.SupportTickets.Domain.Exceptions;

namespace Tecnova.SupportTickets.Tests;

public sealed class TicketStatusRulesTests
{
    [Fact]
    public void ChangeStatus_AllowsTheExpectedForwardProgression()
    {
        var ticket = CreateTicket();

        ticket.ChangeStatus(TicketStatus.InProgress);
        ticket.ChangeStatus(TicketStatus.Resolved);
        ticket.ChangeStatus(TicketStatus.Closed);

        Assert.Equal(TicketStatus.Closed, ticket.Status);
    }

    [Fact]
    public void ChangeStatus_RejectsSkippingAState()
    {
        var ticket = CreateTicket();

        Assert.Throws<InvalidTicketStatusTransitionException>(
            () => ticket.ChangeStatus(TicketStatus.Resolved));
    }

    [Fact]
    public void ChangeStatus_IsIdempotentForTheCurrentState()
    {
        var ticket = CreateTicket();

        ticket.ChangeStatus(TicketStatus.Open);

        Assert.Equal(TicketStatus.Open, ticket.Status);
    }

    [Fact]
    public void ChangeStatus_DoesNotAllowLeavingClosed()
    {
        var ticket = CreateTicket();
        ticket.ChangeStatus(TicketStatus.InProgress);
        ticket.ChangeStatus(TicketStatus.Resolved);
        ticket.ChangeStatus(TicketStatus.Closed);

        Assert.Throws<InvalidTicketStatusTransitionException>(
            () => ticket.ChangeStatus(TicketStatus.Open));
    }

    private static Ticket CreateTicket() =>
        new("Support request", "A sufficiently long description", TicketPriority.Medium, "operator@example.com");
}
