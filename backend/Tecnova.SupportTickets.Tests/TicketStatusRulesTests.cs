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

    [Theory]
    [InlineData(TicketStatus.InProgress, TicketStatus.Open)]
    [InlineData(TicketStatus.Resolved, TicketStatus.InProgress)]
    [InlineData(TicketStatus.Closed, TicketStatus.Resolved)]
    public void ChangeStatus_RejectsMovingBackwards(TicketStatus currentStatus, TicketStatus requestedStatus)
    {
        var ticket = CreateTicket(currentStatus);

        Assert.Throws<InvalidTicketStatusTransitionException>(
            () => ticket.ChangeStatus(requestedStatus));
    }

    [Fact]
    public void ChangeStatus_RejectsUnknownStatusValue()
    {
        var ticket = CreateTicket();

        Assert.Throws<InvalidTicketStatusTransitionException>(
            () => ticket.ChangeStatus((TicketStatus)int.MaxValue));
    }

    private static Ticket CreateTicket(TicketStatus status = TicketStatus.Open)
    {
        var ticket = new Ticket("Support request", "A sufficiently long description", TicketPriority.Medium, "operator@example.com");
        if (status is TicketStatus.InProgress or TicketStatus.Resolved or TicketStatus.Closed)
        {
            ticket.ChangeStatus(TicketStatus.InProgress);
        }

        if (status is TicketStatus.Resolved or TicketStatus.Closed)
        {
            ticket.ChangeStatus(TicketStatus.Resolved);
        }

        if (status == TicketStatus.Closed)
        {
            ticket.ChangeStatus(TicketStatus.Closed);
        }

        return ticket;
    }
}
