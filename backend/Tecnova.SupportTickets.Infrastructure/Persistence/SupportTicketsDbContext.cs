using Microsoft.EntityFrameworkCore;
using Tecnova.SupportTickets.Domain.Entities;

namespace Tecnova.SupportTickets.Infrastructure.Persistence;

public sealed class SupportTicketsDbContext(DbContextOptions<SupportTicketsDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Comment> Comments => Set<Comment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable("Tickets");
            entity.HasKey(ticket => ticket.Id);
            entity.Property(ticket => ticket.Title).HasMaxLength(120).IsRequired();
            entity.Property(ticket => ticket.Description).HasMaxLength(2000).IsRequired();
            entity.Property(ticket => ticket.Priority).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(ticket => ticket.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(ticket => ticket.CreatedBy).HasMaxLength(256).IsRequired();
            entity.HasIndex(ticket => new { ticket.Status, ticket.Priority, ticket.CreatedAt });
            entity.HasIndex(ticket => ticket.CreatedBy);
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.ToTable("Comments");
            entity.HasKey(comment => comment.Id);
            entity.Property(comment => comment.Text).HasMaxLength(1000).IsRequired();
            entity.Property(comment => comment.CreatedBy).HasMaxLength(256).IsRequired();
            entity.HasOne(comment => comment.Ticket)
                .WithMany(ticket => ticket.Comments)
                .HasForeignKey(comment => comment.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(comment => comment.TicketId);
        });
    }
}
