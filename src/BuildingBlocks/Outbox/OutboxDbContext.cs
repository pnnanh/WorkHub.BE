using BuildingBlocks.Outbox;
using BuildingBlocks.Idempotency;
using BuildingBlocks.ScheduledJobs;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Outbox;

// Dedicated, module-agnostic DbContext for Transactional Outbox
public sealed class OutboxDbContext : DbContext
{
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<OutboxDeadLetter> OutboxDeadLetters => Set<OutboxDeadLetter>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();
    public DbSet<ScheduledJob> ScheduledJobs => Set<ScheduledJob>();

    public OutboxDbContext(DbContextOptions<OutboxDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("buildingblocks");
        ConfigureOutboxMessage(modelBuilder);
        ConfigureOutboxDeadLetter(modelBuilder);
        ConfigureProcessedMessage(modelBuilder);
        ConfigureScheduledJob(modelBuilder);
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
        outboxEntity.Property(x => x.Priority).IsRequired().HasDefaultValue(OutboxPriority.Normal);

        outboxEntity.HasIndex(x => new { x.ProcessedOnUtc, x.Priority, x.CreatedOnUtc });
        outboxEntity.HasIndex(x => new { x.AggregateId, x.CreatedOnUtc });
    }

    private static void ConfigureOutboxDeadLetter(ModelBuilder modelBuilder)
    {
        var deadLetterEntity = modelBuilder.Entity<OutboxDeadLetter>();

        deadLetterEntity.ToTable("OutboxMessages_DeadLetter", "buildingblocks");
        deadLetterEntity.HasKey(x => x.Id);
        deadLetterEntity.Property(x => x.Id).ValueGeneratedOnAdd();

        deadLetterEntity.HasIndex(x => x.OriginalMessageId).IsUnique();
        deadLetterEntity.Property(x => x.OriginalMessageId).IsRequired();

        deadLetterEntity.Property(x => x.AggregateType).HasMaxLength(300).IsRequired();
        deadLetterEntity.Property(x => x.AggregateId).IsRequired();

        deadLetterEntity.Property(x => x.EventType).HasMaxLength(500).IsRequired();
        deadLetterEntity.Property(x => x.EventData).IsRequired();

        deadLetterEntity.Property(x => x.CorrelationId);
        deadLetterEntity.Property(x => x.CausationId);

        deadLetterEntity.Property(x => x.CreatedOnUtc).IsRequired();
        deadLetterEntity.Property(x => x.FailedOnUtc).IsRequired();

        deadLetterEntity.Property(x => x.Error).IsRequired();
        deadLetterEntity.Property(x => x.RetryCount).IsRequired();

        deadLetterEntity.HasIndex(x => x.FailedOnUtc);
        deadLetterEntity.HasIndex(x => new { x.AggregateId, x.FailedOnUtc });
    }

    private static void ConfigureScheduledJob(ModelBuilder modelBuilder)
    {
        var jobEntity = modelBuilder.Entity<ScheduledJob>();

        jobEntity.ToTable("ScheduledJobs", "buildingblocks");
        jobEntity.HasKey(x => x.Id);
        jobEntity.Property(x => x.Id).ValueGeneratedNever();

        jobEntity.Property(x => x.JobType).HasMaxLength(200).IsRequired();
        jobEntity.Property(x => x.Payload).IsRequired();
        jobEntity.Property(x => x.ScheduledAt).IsRequired();
        jobEntity.Property(x => x.CreatedAt).IsRequired();

        jobEntity.Property(x => x.Status).HasConversion<int>().IsRequired();
        jobEntity.Property(x => x.RetryCount).IsRequired();
        jobEntity.Property(x => x.MaxRetries).IsRequired();
        jobEntity.Property(x => x.ErrorMessage);
        jobEntity.Property(x => x.Priority).IsRequired();
        jobEntity.Property(x => x.CorrelationId);
        jobEntity.Property(x => x.EntityId);
        jobEntity.Property(x => x.EntityType).HasMaxLength(200);

        jobEntity.HasIndex(x => new { x.Status, x.ScheduledAt, x.Priority });
        jobEntity.HasIndex(x => new { x.EntityType, x.EntityId });
    }

    private static void ConfigureProcessedMessage(ModelBuilder modelBuilder)
    {
        var processedMessageEntity = modelBuilder.Entity<ProcessedMessage>();

        processedMessageEntity.ToTable("ProcessedMessages", "buildingblocks");
        processedMessageEntity.HasKey(x => x.Id);
        processedMessageEntity.Property(x => x.Id).ValueGeneratedNever();

        processedMessageEntity.Property(x => x.MessageId).IsRequired();
        processedMessageEntity.Property(x => x.HandlerType).HasMaxLength(500).IsRequired();
        processedMessageEntity.Property(x => x.ProcessedAt).IsRequired();
        processedMessageEntity.Property(x => x.Metadata).HasMaxLength(2000);
        processedMessageEntity.Property(x => x.Error);

        processedMessageEntity.HasIndex(x => new { x.MessageId, x.HandlerType }).IsUnique();
        processedMessageEntity.HasIndex(x => x.ProcessedAt);
    }
}
