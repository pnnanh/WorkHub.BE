using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Outbox;

// Dedicated, module-agnostic DbContext for Transactional Outbox
public sealed class OutboxDbContext : DbContext
{
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public OutboxDbContext(DbContextOptions<OutboxDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("buildingblocks");
        ConfigureOutboxMessage(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }

    private static void ConfigureOutboxMessage(ModelBuilder modelBuilder)
    {
        var outboxEntity = modelBuilder.Entity<OutboxMessage>();

        outboxEntity.ToTable("OutboxMessages", "buildingblocks");
        outboxEntity.HasKey(x => x.Id);
        outboxEntity.Property(x => x.Id).ValueGeneratedOnAdd();

        outboxEntity.HasIndex(x => x.MessageId).IsUnique();
        outboxEntity.Property(x => x.MessageId).IsRequired();

        outboxEntity.Property(x => x.AggregateType).HasMaxLength(300).IsRequired();
        outboxEntity.Property(x => x.AggregateId).IsRequired();

        outboxEntity.Property(x => x.EventType).HasMaxLength(500).IsRequired();
        outboxEntity.Property(x => x.EventData).IsRequired();

        outboxEntity.Property(x => x.CorrelationId);
        outboxEntity.Property(x => x.CausationId);

        outboxEntity.Property(x => x.CreatedOnUtc).IsRequired();
        outboxEntity.Property(x => x.ProcessedOnUtc);

        outboxEntity.Property(x => x.Error);
        outboxEntity.Property(x => x.RetryCount).IsRequired();

        outboxEntity.HasIndex(x => new { x.ProcessedOnUtc, x.CreatedOnUtc });
        outboxEntity.HasIndex(x => new { x.AggregateId, x.CreatedOnUtc });
    }
}
