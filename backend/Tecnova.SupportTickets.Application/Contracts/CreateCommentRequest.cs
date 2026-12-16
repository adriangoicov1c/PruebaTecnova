using System.ComponentModel.DataAnnotations;

namespace Tecnova.SupportTickets.Application.Contracts;

public sealed class CreateCommentRequest
{
    [Required]
    [StringLength(1000, MinimumLength = 2)]
    public string Text { get; init; } = string.Empty;
}
