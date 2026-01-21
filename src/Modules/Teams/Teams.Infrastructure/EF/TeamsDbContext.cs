using BuildingBlocks.Idempotency;
using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using Teams.Domain.Entities;
using TeamAggregate = Teams.Domain.Aggregates.Team;

namespace Teams.Infrastructure.EF;

public sealed class TeamsDbContext : DbContext, IUnitOfWork
{
    public DbSet<TeamAggregate> Teams => Set<TeamAggregate>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    public TeamsDbContext(DbContextOptions<TeamsDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("teams");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TeamsDbContext).Assembly);
        ConfigureOutboxMessage(modelBuilder);
        ConfigureProcessedMessage(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }

    private static void ConfigureOutboxMessage(ModelBuilder modelBuilder)
    {
        var e = modelBuilder.Entity<OutboxMessage>();
        e.ToTable("OutboxMessages", "buildingblocks");
        e.HasKey(x => x.Id); e.Property(x => x.Id).ValueGeneratedOnAdd();
        e.HasIndex(x => x.MessageId).IsUnique(); e.Property(x => x.MessageId).IsRequired();
        e.Property(x => x.AggregateType).HasMaxLength(300).IsRequired();
        e.Property(x => x.AggregateId).IsRequired();
        e.Property(x => x.EventType).HasMaxLength(500).IsRequired();
        e.Property(x => x.EventData).IsRequired();
        e.Property(x => x.CreatedOnUtc).IsRequired();
        e.Property(x => x.RetryCount).IsRequired();
        e.HasIndex(x => new { x.ProcessedOnUtc, x.CreatedOnUtc });
    }

    private static void ConfigureProcessedMessage(ModelBuilder modelBuilder)
    {
        var e = modelBuilder.Entity<ProcessedMessage>();
        e.ToTable("ProcessedMessages", "buildingblocks");
        e.HasKey(x => x.Id); e.Property(x => x.Id).ValueGeneratedOnAdd();
        e.Property(x => x.MessageId).IsRequired(); e.HasIndex(x => x.MessageId);
        e.Property(x => x.HandlerType).HasMaxLength(500);
        e.HasIndex(x => new { x.MessageId, x.HandlerType });
        e.Property(x => x.ProcessedAt).IsRequired(); e.HasIndex(x => x.ProcessedAt);
        e.Property(x => x.Metadata).HasMaxLength(1000);
        e.Property(x => x.Error).HasMaxLength(2000);
    }
}
