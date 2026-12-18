using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Tecnova.SupportTickets.Application.Contracts;
using Tecnova.SupportTickets.Application.Services;

namespace Tecnova.SupportTickets.Api.Controllers;

/// <summary>Creates, searches, and updates support tickets.</summary>
[ApiController]
[Route("api/tickets")]
public sealed class TicketsController(
    TicketService ticketService,
    ILogger<TicketsController> logger) : ControllerBase
{
    /// <summary>Returns a filtered, searchable, and paginated list of tickets.</summary>
    /// <response code="200">The requested ticket page.</response>
    /// <response code="400">A query parameter is invalid.</response>
    /// <response code="404">No ticket has the supplied identifier.</response>
    /// <response code="409">A comment with the same identifier already exists.</response>
    /// <response code="500">An internal unexpected error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PageResult<TicketDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PageResult<TicketDto>>> GetTickets(
        [FromQuery] TicketListQuery query,
        CancellationToken cancellationToken)
    {
        var result = await ticketService.GetTicketsAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Gets one ticket by its identifier.</summary>
    /// <response code="200">The requested ticket.</response>
    /// <response code="400">The request is invalid.</response>
    /// <response code="404">No ticket has the supplied identifier.</response>
    /// <response code="409">A comment with the same identifier already exists.</response>
    /// <response code="500">An internal unexpected error occurred.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TicketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TicketDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var ticket = await ticketService.GetByIdAsync(id, cancellationToken);
        return Ok(ticket);
    }

    /// <summary>Creates a ticket. The creator is taken from the X-User header.</summary>
    /// <response code="201">The ticket was created.</response>
    /// <response code="400">The request or X-User header is invalid.</response>
    /// <response code="404">No ticket has the supplied identifier.</response>
    /// <response code="409">A ticket with the same identifier already exists.</response>
    /// <response code="500">An internal unexpected error occurred.</response>
    [HttpPost]
    [ProducesResponseType(typeof(TicketDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TicketDto>> Create(
        [FromBody] CreateTicketRequest request,
        [FromHeader(Name = "X-User"), Required, StringLength(256, MinimumLength = 1)] string createdBy,
        CancellationToken cancellationToken)
    {
        var ticket = await ticketService.CreateAsync(request, createdBy, cancellationToken);
        logger.LogInformation("Created ticket {TicketId}", ticket.Id);
        return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, ticket);
    }

    /// <summary>Updates the title, description, and priority of a ticket.</summary>
    /// <response code="200">The ticket was updated.</response>
    /// <response code="400">The request is invalid.</response>
    /// <response code="404">No ticket has the supplied identifier.</response>
    /// <response code="409">A ticket with the same identifier already exists.</response>
    /// <response code="500">An internal unexpected error occurred.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TicketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TicketDto>> Update(
        Guid id,
        [FromBody] UpdateTicketRequest request,
        CancellationToken cancellationToken)
    {
        var ticket = await ticketService.UpdateAsync(id, request, cancellationToken);
        logger.LogInformation("Updated ticket {TicketId}", ticket.Id);
        return Ok(ticket);
    }

    /// <summary>Moves a ticket to its next valid status.</summary>
    /// <response code="200">The ticket status was updated.</response>
    /// <response code="400">The request is invalid.</response>
    /// <response code="404">No ticket has the supplied identifier.</response>
    /// <response code="409">The requested status transition is not allowed.</response>
    /// <response code="500">An internal unexpected error occurred.</response>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(TicketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TicketDto>> ChangeStatus(
        Guid id,
        [FromBody] ChangeTicketStatusRequest request,
        CancellationToken cancellationToken)
    {
        var ticket = await ticketService.ChangeStatusAsync(id, request, cancellationToken);
        logger.LogInformation("Changed ticket {TicketId} to {TicketStatus}", ticket.Id, ticket.Status);
        return Ok(ticket);
    }
}
