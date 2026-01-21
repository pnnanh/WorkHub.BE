using BuildingBlocks.Idempotency;
using BuildingBlocks.Outbox;
using Meetings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using MeetingAggregate = Meetings.Domain.Aggregates.Meeting;

namespace Meetings.Infrastructure.EF;

public sealed class MeetingsDbContext : DbContext, IUnitOfWork
{
    public DbSet<MeetingAggregate> Meetings => Set<MeetingAggregate>();
    public DbSet<MeetingAttendee> MeetingAttendees => Set<MeetingAttendee>();
    public DbSet<AgendaItem> AgendaItems => Set<AgendaItem>();
    public DbSet<ActionItem> ActionItems => Set<ActionItem>();
    
    // PLAN A: Shared outbox table for reliable event delivery
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    
    // PLAN B: Idempotency tracking for event consumers
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();


    public MeetingsDbContext(DbContextOptions<MeetingsDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("meetings");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MeetingsDbContext).Assembly);
        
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

    private static void ConfigureProcessedMessage(ModelBuilder modelBuilder)
    {
        var processedEntity = modelBuilder.Entity<ProcessedMessage>();
        
        processedEntity.ToTable("ProcessedMessages", "buildingblocks");
        
        processedEntity.HasKey(x => x.Id);
        processedEntity.Property(x => x.Id).ValueGeneratedOnAdd();
        
        processedEntity.Property(x => x.MessageId).IsRequired();
        processedEntity.HasIndex(x => x.MessageId);
        
        processedEntity.Property(x => x.HandlerType).HasMaxLength(500);
        
        processedEntity.HasIndex(x => new { x.MessageId, x.HandlerType });
        
        processedEntity.Property(x => x.ProcessedAt).IsRequired();
        processedEntity.HasIndex(x => x.ProcessedAt);
        
        processedEntity.Property(x => x.Metadata).HasMaxLength(1000);
        processedEntity.Property(x => x.Error).HasMaxLength(2000);
    }
}

