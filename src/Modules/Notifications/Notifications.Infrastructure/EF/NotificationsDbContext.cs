using BuildingBlocks.Idempotency;
using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using NotificationAggregate = Notifications.Domain.Aggregates.Notification;

namespace Notifications.Infrastructure.EF;

public sealed class NotificationsDbContext : DbContext, IUnitOfWork
{
    public DbSet<NotificationAggregate> Notifications => Set<NotificationAggregate>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    public NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("notifications");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NotificationsDbContext).Assembly);
        ConfigureOutboxMessage(modelBuilder);
        ConfigureProcessedMessage(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }

    private static void ConfigureOutboxMessage(ModelBuilder m) { var e = m.Entity<OutboxMessage>(); e.ToTable("OutboxMessages", "buildingblocks"); e.HasKey(x => x.Id); e.Property(x => x.Id).ValueGeneratedOnAdd(); e.HasIndex(x => x.MessageId).IsUnique(); e.Property(x => x.MessageId).IsRequired(); e.Property(x => x.AggregateType).HasMaxLength(300).IsRequired(); e.Property(x => x.AggregateId).IsRequired(); e.Property(x => x.EventType).HasMaxLength(500).IsRequired(); e.Property(x => x.EventData).IsRequired(); e.Property(x => x.CreatedOnUtc).IsRequired(); e.Property(x => x.RetryCount).IsRequired(); e.HasIndex(x => new { x.ProcessedOnUtc, x.CreatedOnUtc }); }
    private static void ConfigureProcessedMessage(ModelBuilder m) { var e = m.Entity<ProcessedMessage>(); e.ToTable("ProcessedMessages", "buildingblocks"); e.HasKey(x => x.Id); e.Property(x => x.Id).ValueGeneratedOnAdd(); e.Property(x => x.MessageId).IsRequired(); e.HasIndex(x => x.MessageId); e.Property(x => x.HandlerType).HasMaxLength(500); e.HasIndex(x => new { x.MessageId, x.HandlerType }); e.Property(x => x.ProcessedAt).IsRequired(); e.HasIndex(x => x.ProcessedAt); e.Property(x => x.Metadata).HasMaxLength(1000); e.Property(x => x.Error).HasMaxLength(2000); }
}
