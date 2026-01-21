using BuildingBlocks.Idempotency;
using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using Tasks.Domain.Entities;
using TaskAggregate = Tasks.Domain.Aggregates.Task;

namespace Tasks.Infrastructure.EF;

public sealed class TasksDbContext : DbContext, IUnitOfWork
{
    public DbSet<TaskAggregate> Tasks => Set<TaskAggregate>();
    public DbSet<TaskComment> TaskComments => Set<TaskComment>();
    
    // PLAN A: Shared outbox table for reliable event delivery
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    
    // PLAN B: Idempotency tracking for event consumers
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    public TasksDbContext(DbContextOptions<TasksDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("tasks");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TasksDbContext).Assembly);
        
        // PLAN A: Configure shared outbox table in buildingblocks schema
        ConfigureOutboxMessage(modelBuilder);
        
        // PLAN B: Configure idempotency tracking in buildingblocks schema
        ConfigureProcessedMessage(modelBuilder);
        
        base.OnModelCreating(modelBuilder);
    }

    private static void ConfigureOutboxMessage(ModelBuilder modelBuilder)
    {
        var outboxEntity = modelBuilder.Entity<OutboxMessage>();
        
        outboxEntity.ToTable("OutboxMessages", "buildingblocks");
        
        // Technical PK (BIGINT IDENTITY)
        outboxEntity.HasKey(x => x.Id);
        outboxEntity.Property(x => x.Id).ValueGeneratedOnAdd();
        
        // Logical ID for idempotency
        outboxEntity.HasIndex(x => x.MessageId).IsUnique();
        outboxEntity.Property(x => x.MessageId).IsRequired();
        
        // Aggregate metadata
        outboxEntity.Property(x => x.AggregateType).HasMaxLength(300).IsRequired();
        outboxEntity.Property(x => x.AggregateId).IsRequired();
        
        // Event metadata
        outboxEntity.Property(x => x.EventType).HasMaxLength(500).IsRequired();
        outboxEntity.Property(x => x.EventData).IsRequired();
        
        // Tracing
        outboxEntity.Property(x => x.CorrelationId);
        outboxEntity.Property(x => x.CausationId);
        
        // Timestamps
        outboxEntity.Property(x => x.CreatedOnUtc).IsRequired();
        outboxEntity.Property(x => x.ProcessedOnUtc);
        
        // Error tracking
        outboxEntity.Property(x => x.Error);
        outboxEntity.Property(x => x.RetryCount).IsRequired();
        
        // Indexes
        outboxEntity.HasIndex(x => new { x.ProcessedOnUtc, x.CreatedOnUtc });
        outboxEntity.HasIndex(x => new { x.AggregateId, x.CreatedOnUtc });
    }

    private static void ConfigureProcessedMessage(ModelBuilder modelBuilder)
    {
        var processedEntity = modelBuilder.Entity<ProcessedMessage>();
        
        processedEntity.ToTable("ProcessedMessages", "buildingblocks");
        
        // Primary key
        processedEntity.HasKey(x => x.Id);
        processedEntity.Property(x => x.Id).ValueGeneratedOnAdd();
        
        // MessageId (for correlation with OutboxMessage)
        processedEntity.Property(x => x.MessageId).IsRequired();
        processedEntity.HasIndex(x => x.MessageId);
        
        // HandlerType (optional, for fine-grained idempotency)
        processedEntity.Property(x => x.HandlerType).HasMaxLength(500);
        
        // Composite index for fast lookups
        processedEntity.HasIndex(x => new { x.MessageId, x.HandlerType });
        
        // Timestamp
        processedEntity.Property(x => x.ProcessedAt).IsRequired();
        processedEntity.HasIndex(x => x.ProcessedAt); // For cleanup queries
        
        // Metadata and Error
        processedEntity.Property(x => x.Metadata).HasMaxLength(1000);
        processedEntity.Property(x => x.Error).HasMaxLength(2000);
    }
}


