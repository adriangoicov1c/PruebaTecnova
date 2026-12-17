using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Tecnova.SupportTickets.Api.Errors;
using Tecnova.SupportTickets.Application.Exceptions;
using Tecnova.SupportTickets.Domain.Entities;
using Tecnova.SupportTickets.Domain.Exceptions;

namespace Tecnova.SupportTickets.Tests;

public sealed class ApiExceptionHandlerTests
{
    [Theory]
    [MemberData(nameof(ExceptionCases))]
    public async Task TryHandleAsync_WritesExpectedProblemDetails(
        Exception exception,
        int expectedStatus,
        string expectedTitle,
        string expectedDetail)
    {
        using var services = new ServiceCollection()
            .AddLogging()
            .AddProblemDetails()
            .BuildServiceProvider();
        using var responseBody = new MemoryStream();
        var context = new DefaultHttpContext
        {
            RequestServices = services
        };
        context.Request.Path = "/api/test";
        context.TraceIdentifier = "integration-trace";
        context.Response.Body = responseBody;

        var handler = new ApiExceptionHandler(
            services.GetRequiredService<ILogger<ApiExceptionHandler>>(),
            services.GetRequiredService<IProblemDetailsService>());

        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(expectedStatus, context.Response.StatusCode);

        responseBody.Position = 0;
        using var document = await JsonDocument.ParseAsync(responseBody);
        var problem = document.RootElement;
        Assert.Equal(expectedStatus, problem.GetProperty("status").GetInt32());
        Assert.Equal(expectedTitle, problem.GetProperty("title").GetString());
        Assert.Equal(expectedDetail, problem.GetProperty("detail").GetString());
        Assert.Equal("/api/test", problem.GetProperty("instance").GetString());
        Assert.Equal("integration-trace", problem.GetProperty("traceId").GetString());
    }

    public static IEnumerable<object[]> ExceptionCases()
    {
        yield return new object[]
        {
            new NotFoundException("Ticket was not found."),
            StatusCodes.Status404NotFound,
            "Resource not found",
            "Ticket was not found."
        };
        yield return new object[]
        {
            new InvalidTicketStatusTransitionException(TicketStatus.Open, TicketStatus.Resolved),
            StatusCodes.Status409Conflict,
            "Ticket status conflict",
            "Cannot change ticket status from Open to Resolved."
        };
        yield return new object[]
        {
            new BadHttpRequestException("Malformed request."),
            StatusCodes.Status400BadRequest,
            "Invalid request",
            "Malformed request."
        };
        yield return new object[]
        {
            new JsonException("Malformed JSON."),
            StatusCodes.Status400BadRequest,
            "Invalid request",
            "Malformed JSON."
        };
        yield return new object[]
        {
            new ValidationException("Invalid value."),
            StatusCodes.Status400BadRequest,
            "Invalid request",
            "Invalid value."
        };
        yield return new object[]
        {
            new InvalidOperationException("Sensitive internal detail."),
            StatusCodes.Status500InternalServerError,
            "An unexpected error occurred",
            "The request could not be completed."
        };
    }
}
