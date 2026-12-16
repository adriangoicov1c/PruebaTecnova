using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tecnova.SupportTickets.Application.Abstractions;
using Tecnova.SupportTickets.Infrastructure.Persistence;

namespace Tecnova.SupportTickets.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("SupportTickets")
            ?? throw new InvalidOperationException("Connection string 'SupportTickets' is not configured.");

        services.AddDbContext<SupportTicketsDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<ITicketRepository, TicketRepository>();
        return services;
    }
}
