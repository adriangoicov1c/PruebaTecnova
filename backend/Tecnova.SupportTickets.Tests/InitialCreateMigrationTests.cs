using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Tecnova.SupportTickets.Infrastructure.Persistence;
using Tecnova.SupportTickets.Infrastructure.Persistence.Migrations;

namespace Tecnova.SupportTickets.Tests;

public sealed class InitialCreateMigrationTests
{
    [Fact]
    public void InitialCreate_DefinesTheExpectedTablesAndRelationship()
    {
        var migration = new InitialCreate();
        var createTables = migration.UpOperations.OfType<CreateTableOperation>().ToArray();

        Assert.Equal(
            new[] { "Comments", "Tickets" },
            createTables.Select(operation => operation.Name).OrderBy(name => name, StringComparer.Ordinal));

        var tickets = Assert.Single(createTables, operation => operation.Name == "Tickets");
        Assert.Equal("nvarchar(120)", Assert.Single(tickets.Columns, column => column.Name == "Title").ColumnType);

        var comments = Assert.Single(createTables, operation => operation.Name == "Comments");
        var ticketForeignKey = Assert.Single(comments.ForeignKeys);
        Assert.Equal("Tickets", ticketForeignKey.PrincipalTable);
        Assert.Equal(ReferentialAction.Cascade, ticketForeignKey.OnDelete);

        Assert.Equal(
            new[] { "Comments", "Tickets" },
            migration.DownOperations
                .OfType<DropTableOperation>()
                .Select(operation => operation.Name)
                .OrderBy(name => name, StringComparer.Ordinal));
    }

    [Fact]
    public void InitialCreate_TargetModelContainsTheSameTablesAsTheMigration()
    {
        var migration = new InitialCreate();

        Assert.Equal(new[] { "Comments", "Tickets" }, GetTableNames(migration.TargetModel));
    }

    [Fact]
    public void ModelSnapshot_MatchesTheConfiguredContextModel()
    {
        var options = new DbContextOptionsBuilder<SupportTicketsDbContext>()
            .UseSqlServer("Server=localhost;Database=TecnovaSupportTicketsTests;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;

        using var dbContext = new SupportTicketsDbContext(options);
        var migrationsAssembly = dbContext.GetService<IMigrationsAssembly>();
        var snapshot = Assert.IsAssignableFrom<ModelSnapshot>(migrationsAssembly.ModelSnapshot);

        Assert.Equal(GetTableNames(dbContext.Model), GetTableNames(snapshot.Model));
    }

    private static string[] GetTableNames(Microsoft.EntityFrameworkCore.Metadata.IModel model)
    {
        return model.GetEntityTypes()
            .Select(entityType => entityType.GetTableName())
            .OfType<string>()
            .OrderBy(tableName => tableName, StringComparer.Ordinal)
            .ToArray();
    }
}
