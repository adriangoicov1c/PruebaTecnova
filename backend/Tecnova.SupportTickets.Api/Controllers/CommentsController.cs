using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Tecnova.SupportTickets.Application.Contracts;
using Tecnova.SupportTickets.Application.Services;

namespace Tecnova.SupportTickets.Api.Controllers;

/// <summary>Reads and creates comments on a support ticket.</summary>
[ApiController]
[Route("api/tickets/{ticketId:guid}/comments")]
public sealed class CommentsController(
    TicketService ticketService,
    ILogger<CommentsController> logger) : ControllerBase
{
    /// <summary>Lists comments for a ticket in creation order.</summary>
    /// <response code="200">The ticket comments.</response>
    /// <response code="404">No ticket has the supplied identifier.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CommentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CommentDto>>> GetComments(
        Guid ticketId,
        CancellationToken cancellationToken)
    {
        var comments = await ticketService.GetCommentsAsync(ticketId, cancellationToken);
        return Ok(comments);
    }

    /// <summary>Adds a comment. The creator is taken from the X-User header.</summary>
    /// <response code="201">The comment was created.</response>
    /// <response code="400">The request or X-User header is invalid.</response>
    /// <response code="404">No ticket has the supplied identifier.</response>
    [HttpPost]
    [ProducesResponseType(typeof(CommentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentDto>> AddComment(
        Guid ticketId,
        [FromBody] CreateCommentRequest request,
        [FromHeader(Name = "X-User"), Required, StringLength(256, MinimumLength = 1)] string createdBy,
        CancellationToken cancellationToken)
    {
        var comment = await ticketService.AddCommentAsync(ticketId, request, createdBy, cancellationToken);
        logger.LogInformation("Added comment {CommentId} to ticket {TicketId}", comment.Id, ticketId);
        return CreatedAtAction(nameof(GetComments), new { ticketId }, comment);
    }
}
