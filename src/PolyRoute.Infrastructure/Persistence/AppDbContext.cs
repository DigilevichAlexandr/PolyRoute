using Microsoft.EntityFrameworkCore;
using PolyRoute.Domain.Entities;

namespace PolyRoute.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<IncomingMessage> IncomingMessages => Set<IncomingMessage>();

    public DbSet<BitrixSyncLog> BitrixSyncLogs => Set<BitrixSyncLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IncomingMessage>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.SenderId).HasMaxLength(256);
            e.Property(x => x.ExternalId).HasMaxLength(128);
            e.Property(x => x.SenderName).HasMaxLength(256);
            e.Property(x => x.RawText).HasMaxLength(16000);
            e.Property(x => x.Category).HasMaxLength(128);
            e.Property(x => x.Urgency).HasMaxLength(32);
            e.Property(x => x.AssignedManagerKey).HasMaxLength(64);
            e.Property(x => x.ClassificationJson).HasMaxLength(8000);
            e.Property(x => x.LastError).HasMaxLength(4000);
            e.HasIndex(x => x.ReceivedAtUtc);
            e.HasIndex(x => new { x.State, x.NextRetryAtUtc });
        });

        modelBuilder.Entity<BitrixSyncLog>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Operation).HasMaxLength(128);
            e.Property(x => x.RequestSummary).HasMaxLength(4000);
            e.Property(x => x.ResponseSummary).HasMaxLength(4000);
            e.HasOne(x => x.IncomingMessage)
                .WithMany(m => m.BitrixLogs)
                .HasForeignKey(x => x.IncomingMessageId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
