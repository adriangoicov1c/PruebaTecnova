using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tecnova.SupportTickets.Application.Contracts;
using Tecnova.SupportTickets.Domain.Entities;
using Tecnova.SupportTickets.Infrastructure.Persistence;

namespace Tecnova.SupportTickets.Tests;

[Trait("Category", "Integration")]
public sealed class TicketsApiIntegrationTests : IClassFixture<SupportTicketsApiFactory>, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly SupportTicketsApiFactory factory;
    private readonly HttpClient client;

    public TicketsApiIntegrationTests(SupportTicketsApiFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task TicketWorkflow_CreatesReadsUpdatesChangesStatusAndAddsComments()
    {
        await ResetDatabaseAsync();

        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/tickets")
        {
            Content = JsonContent.Create(new
            {
                title = "Integration ticket",
                description = "Created to exercise the complete API workflow.",
                priority = "High"
            })
        };
        createRequest.Headers.Add("X-User", "tester@example.com");

        using var createResponse = await client.SendAsync(createRequest);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var createdTicket = await ReadJsonAsync<TicketDto>(createResponse);
        Assert.NotEqual(Guid.Empty, createdTicket.Id);
        Assert.Equal(TicketStatus.Open, createdTicket.Status);
        Assert.Equal(TicketPriority.High, createdTicket.Priority);
        Assert.Equal("tester@example.com", createdTicket.CreatedBy);
        Assert.Contains(createdTicket.Id.ToString(), createResponse.Headers.Location!.ToString());

        using var listResponse = await client.GetAsync(
            "/api/tickets?status=Open&priority=High&q=Integration&page=1&pageSize=10&sortBy=title&sortDirection=asc");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var page = await ReadJsonAsync<PageResult<TicketDto>>(listResponse);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(createdTicket.Id, Assert.Single(page.Items).Id);

        using var getResponse = await client.GetAsync($"/api/tickets/{createdTicket.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Equal(createdTicket.Id, (await ReadJsonAsync<TicketDto>(getResponse)).Id);

        using var updateResponse = await client.PutAsJsonAsync(
            $"/api/tickets/{createdTicket.Id}",
            new
            {
                title = "Updated integration ticket",
                description = "The ticket has been updated through the API.",
                priority = "Medium"
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updatedTicket = await ReadJsonAsync<TicketDto>(updateResponse);
        Assert.Equal("Updated integration ticket", updatedTicket.Title);
        Assert.Equal(TicketPriority.Medium, updatedTicket.Priority);

        foreach (var status in new[] { "InProgress", "Resolved", "Closed" })
        {
            using var statusResponse = await client.PatchAsJsonAsync(
                $"/api/tickets/{createdTicket.Id}/status",
                new { status });
            Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
            Assert.Equal(
                Enum.Parse<TicketStatus>(status),
                (await ReadJsonAsync<TicketDto>(statusResponse)).Status);
        }

        using var addCommentRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/tickets/{createdTicket.Id}/comments")
        {
            Content = JsonContent.Create(new { text = "Comment created by integration test." })
        };
        addCommentRequest.Headers.Add("X-User", "commenter@example.com");

        using var addCommentResponse = await client.SendAsync(addCommentRequest);
        Assert.Equal(HttpStatusCode.Created, addCommentResponse.StatusCode);
        var createdComment = await ReadJsonAsync<CommentDto>(addCommentResponse);
        Assert.Equal(createdTicket.Id, createdComment.TicketId);
        Assert.Equal("commenter@example.com", createdComment.CreatedBy);

        using var commentsResponse = await client.GetAsync($"/api/tickets/{createdTicket.Id}/comments");
        Assert.Equal(HttpStatusCode.OK, commentsResponse.StatusCode);
        var comments = await ReadJsonAsync<List<CommentDto>>(commentsResponse);
        Assert.Equal(createdComment.Id, Assert.Single(comments).Id);
    }

    [Fact]
    public async Task GetTickets_FiltersSearchesPaginatesAndSortsResults()
    {
        await ResetDatabaseAsync();
        await SeedTicketsAsync(
            CreateTicket("Support Alpha", "Alpha description for search", TicketPriority.High),
            CreateTicket("Support Bravo", "Bravo description for search", TicketPriority.High),
            CreateTicket("Support Charlie", "Charlie description for search", TicketPriority.High),
            CreateTicket("Unrelated ticket", "Does not match the query", TicketPriority.Low, TicketStatus.Open),
            CreateTicket("Support in progress", "Does not match the status", TicketPriority.High, TicketStatus.InProgress));

        using var response = await client.GetAsync(
            "/api/tickets?status=Open&priority=High&q=Support&page=1&pageSize=2&sortBy=title&sortDirection=asc");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await ReadJsonAsync<PageResult<TicketDto>>(response);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(1, page.Page);
        Assert.Equal(2, page.PageSize);
        Assert.Equal(new[] { "Support Alpha", "Support Bravo" }, page.Items.Select(ticket => ticket.Title));
    }

    [Fact]
    public async Task GetTickets_SupportsEverySortFieldAndDirection()
    {
        await ResetDatabaseAsync();

        var tickets = new[]
        {
            CreateTicket("Alpha", "Description Alpha", TicketPriority.High, TicketStatus.Closed),
            CreateTicket("Bravo", "Description Bravo", TicketPriority.Low, TicketStatus.Open),
            CreateTicket("Charlie", "Description Charlie", TicketPriority.Medium, TicketStatus.InProgress),
            CreateTicket("Delta", "Description Delta", TicketPriority.Critical, TicketStatus.Resolved)
        };
        await SeedTicketsWithTimestampsAsync(tickets);

        var cases = new[]
        {
            ("createdAt", "asc", (string[]?)new[] { "Alpha", "Bravo", "Charlie", "Delta" }),
            ("createdAt", "desc", (string[]?)new[] { "Delta", "Charlie", "Bravo", "Alpha" }),
            ("updatedAt", "asc", (string[]?)new[] { "Alpha", "Bravo", "Charlie", "Delta" }),
            ("updatedAt", "desc", (string[]?)new[] { "Delta", "Charlie", "Bravo", "Alpha" }),
            ("title", "asc", new[] { "Alpha", "Bravo", "Charlie", "Delta" }),
            ("title", "desc", new[] { "Delta", "Charlie", "Bravo", "Alpha" }),
            ("priority", "asc", (string[]?)null),
            ("priority", "desc", (string[]?)null),
            ("status", "asc", (string[]?)null),
            ("status", "desc", (string[]?)null)
        };

        foreach (var (sortBy, sortDirection, expectedTitles) in cases)
        {
            using var response = await client.GetAsync(
                $"/api/tickets?sortBy={sortBy}&sortDirection={sortDirection}&pageSize=100");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var page = await ReadJsonAsync<PageResult<TicketDto>>(response);
            if (expectedTitles is null)
            {
                Assert.Equal(
                    new[] { "Alpha", "Bravo", "Charlie", "Delta" },
                    page.Items.Select(ticket => ticket.Title).OrderBy(title => title, StringComparer.Ordinal));
            }
            else
            {
                Assert.Equal(expectedTitles, page.Items.Select(ticket => ticket.Title));
            }
        }
    }

    [Theory]
    [MemberData(nameof(InvalidTicketListQueries))]
    public async Task GetTickets_InvalidQuery_ReturnsValidationProblem(string query)
    {
        await ResetDatabaseAsync();

        using var response = await client.GetAsync($"/api/tickets{query}");

        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task GetTicket_UnknownId_ReturnsNotFoundProblem()
    {
        await ResetDatabaseAsync();

        using var response = await client.GetAsync($"/api/tickets/{Guid.NewGuid()}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Resource not found");
    }

    [Fact]
    public async Task CreateTicket_MissingUserHeader_ReturnsValidationProblem()
    {
        await ResetDatabaseAsync();

        using var response = await client.PostAsJsonAsync(
            "/api/tickets",
            new { title = "Valid title", description = "A sufficiently long description.", priority = "Low" });

        await AssertValidationProblemAsync(response);
    }

    [Theory]
    [InlineData("{\"title\":\"Tiny\",\"description\":\"A sufficiently long description.\",\"priority\":\"Low\"}")]
    [InlineData("{\"title\":\"Valid title\",\"description\":\"Too short\",\"priority\":\"Low\"}")]
    [InlineData("{\"title\":\"Valid title\",\"description\":\"A sufficiently long description.\",\"priority\":\"Unknown\"}")]
    public async Task CreateTicket_InvalidBody_ReturnsValidationProblem(string body)
    {
        await ResetDatabaseAsync();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tickets")
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-User", "tester@example.com");

        using var response = await client.SendAsync(request);

        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task CreateTicket_UserHeaderExceedingLimit_ReturnsValidationProblem()
    {
        await ResetDatabaseAsync();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tickets")
        {
            Content = JsonContent.Create(new
            {
                title = "Valid title",
                description = "A sufficiently long description.",
                priority = "Low"
            })
        };
        request.Headers.Add("X-User", new string('u', 257));

        using var response = await client.SendAsync(request);

        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task UpdateTicket_UnknownId_ReturnsNotFoundProblem()
    {
        await ResetDatabaseAsync();

        using var response = await client.PutAsJsonAsync(
            $"/api/tickets/{Guid.NewGuid()}",
            new { title = "Updated title", description = "A sufficiently long description.", priority = "Low" });

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Resource not found");
    }

    [Fact]
    public async Task UpdateTicket_InvalidBody_ReturnsValidationProblem()
    {
        await ResetDatabaseAsync();

        using var response = await client.PutAsJsonAsync(
            $"/api/tickets/{Guid.NewGuid()}",
            new { title = "Bad", description = "A sufficiently long description.", priority = "Low" });

        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task ChangeStatus_UnknownId_ReturnsNotFoundProblem()
    {
        await ResetDatabaseAsync();

        using var response = await client.PatchAsJsonAsync(
            $"/api/tickets/{Guid.NewGuid()}/status",
            new { status = "InProgress" });

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Resource not found");
    }

    [Fact]
    public async Task ChangeStatus_InvalidTransition_ReturnsConflictProblem()
    {
        await ResetDatabaseAsync();
        var ticket = CreateTicket("Open ticket", "A sufficiently long description.", TicketPriority.Medium);
        await SeedTicketsAsync(ticket);

        using var response = await client.PatchAsJsonAsync(
            $"/api/tickets/{ticket.Id}/status",
            new { status = "Resolved" });

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Ticket status conflict");
    }

    [Fact]
    public async Task ChangeStatus_InvalidEnumValue_ReturnsValidationProblem()
    {
        await ResetDatabaseAsync();
        var ticket = CreateTicket("Open ticket", "A sufficiently long description.", TicketPriority.Medium);
        await SeedTicketsAsync(ticket);

        using var response = await client.PatchAsJsonAsync(
            $"/api/tickets/{ticket.Id}/status",
            new { status = "Unknown" });

        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task GetComments_UnknownTicket_ReturnsNotFoundProblem()
    {
        await ResetDatabaseAsync();

        using var response = await client.GetAsync($"/api/tickets/{Guid.NewGuid()}/comments");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Resource not found");
    }

    [Fact]
    public async Task GetComments_ReturnsCommentsInCreationOrder()
    {
        await ResetDatabaseAsync();
        var ticket = CreateTicket("Commented ticket", "A sufficiently long description.", TicketPriority.Medium);
        await SeedTicketAndCommentsAsync(
            ticket,
            new Comment(ticket.Id, "Older comment", "first@example.com"),
            new Comment(ticket.Id, "Newer comment", "second@example.com"));

        using var response = await client.GetAsync($"/api/tickets/{ticket.Id}/comments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var comments = await ReadJsonAsync<List<CommentDto>>(response);
        Assert.Equal(new[] { "Older comment", "Newer comment" }, comments.Select(comment => comment.Text));
    }

    [Fact]
    public async Task AddComment_UnknownTicket_ReturnsNotFoundProblem()
    {
        await ResetDatabaseAsync();
        using var request = CreateCommentRequest(Guid.NewGuid(), "Valid comment", "tester@example.com");

        using var response = await client.SendAsync(request);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Resource not found");
    }

    [Fact]
    public async Task AddComment_MissingUserHeader_ReturnsValidationProblem()
    {
        await ResetDatabaseAsync();
        var ticket = CreateTicket("Commented ticket", "A sufficiently long description.", TicketPriority.Medium);
        await SeedTicketsAsync(ticket);

        using var response = await client.PostAsJsonAsync(
            $"/api/tickets/{ticket.Id}/comments",
            new { text = "A valid comment." });

        await AssertValidationProblemAsync(response);
    }

    [Theory]
    [InlineData("x")]
    [InlineData("")]
    public async Task AddComment_InvalidText_ReturnsValidationProblem(string text)
    {
        await ResetDatabaseAsync();
        var ticket = CreateTicket("Commented ticket", "A sufficiently long description.", TicketPriority.Medium);
        await SeedTicketsAsync(ticket);
        using var request = CreateCommentRequest(ticket.Id, text, "tester@example.com");

        using var response = await client.SendAsync(request);

        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task Swagger_IsAvailableInDevelopment()
    {
        await ResetDatabaseAsync();

        using var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public static IEnumerable<object[]> InvalidTicketListQueries()
    {
        yield return new object[] { "?page=0" };
        yield return new object[] { "?pageSize=101" };
        yield return new object[] { "?status=Unknown" };
        yield return new object[] { "?priority=Urgent" };
        yield return new object[] { "?sortBy=created" };
        yield return new object[] { "?sortDirection=sideways" };
        yield return new object[] { $"?q={new string('q', 201)}" };
    }

    public void Dispose() => client.Dispose();

    private async Task ResetDatabaseAsync()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportTicketsDbContext>();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.EnsureCreatedAsync();
    }

    private async Task SeedTicketsAsync(params Ticket[] tickets)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportTicketsDbContext>();
        dbContext.Tickets.AddRange(tickets);
        await dbContext.SaveChangesAsync();
    }

    private async Task SeedTicketsWithTimestampsAsync(params Ticket[] tickets)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportTicketsDbContext>();
        var baseTime = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

        for (var index = 0; index < tickets.Length; index++)
        {
            var ticket = tickets[index];
            dbContext.Tickets.Add(ticket);
            dbContext.Entry(ticket).Property(item => item.CreatedAt).CurrentValue = baseTime.AddDays(index);
            dbContext.Entry(ticket).Property(item => item.UpdatedAt).CurrentValue = baseTime.AddDays(index);
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task SeedTicketAndCommentsAsync(Ticket ticket, params Comment[] comments)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportTicketsDbContext>();
        dbContext.Tickets.Add(ticket);

        var baseTime = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        for (var index = 0; index < comments.Length; index++)
        {
            var comment = comments[index];
            dbContext.Comments.Add(comment);
            dbContext.Entry(comment).Property(item => item.CreatedAt).CurrentValue = baseTime.AddMinutes(index);
        }

        await dbContext.SaveChangesAsync();
    }

    private static Ticket CreateTicket(
        string title,
        string description,
        TicketPriority priority,
        TicketStatus status = TicketStatus.Open)
    {
        var ticket = new Ticket(title, description, priority, "seed@example.com");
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

    private static HttpRequestMessage CreateCommentRequest(Guid ticketId, string text, string? user)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tickets/{ticketId}/comments")
        {
            Content = JsonContent.Create(new { text })
        };
        if (user is not null)
        {
            request.Headers.Add("X-User", user);
        }

        return request;
    }

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response)
    {
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions)
            ?? throw new InvalidOperationException($"Expected a {typeof(T).Name} response body.");
    }

    private static async Task AssertValidationProblemAsync(HttpResponseMessage response)
    {
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.Equal(JsonValueKind.Object, errors.ValueKind);
    }

    private static async Task AssertProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode statusCode,
        string? title = null)
    {
        Assert.Equal(statusCode, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var problem = document.RootElement;
        Assert.Equal((int)statusCode, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));
        if (title is not null)
        {
            Assert.Equal(title, problem.GetProperty("title").GetString());
        }
    }
}

public sealed class SupportTicketsApiFactory : WebApplicationFactory<Program>
{
    private readonly string databaseName = $"SupportTicketsIntegration-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<SupportTicketsDbContext>>();
            services.RemoveAll<SupportTicketsDbContext>();
            services.AddDbContext<SupportTicketsDbContext>(options =>
                options.UseInMemoryDatabase(databaseName));
        });
    }
}
