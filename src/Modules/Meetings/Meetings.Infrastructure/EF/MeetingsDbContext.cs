using BuildingBlocks.Persistence;
using Meetings.Application;
using Meetings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using MeetingAggregate = Meetings.Domain.Aggregates.Meeting;

namespace Meetings.Infrastructure.EF;

public sealed class MeetingsDbContext : DbContext, IMeetingsUnitOfWork
{
    public DbSet<MeetingAggregate> Meetings => Set<MeetingAggregate>();
    public DbSet<MeetingAttendee> MeetingAttendees => Set<MeetingAttendee>();
    public DbSet<AgendaItem> AgendaItems => Set<AgendaItem>();
    public DbSet<ActionItem> ActionItems => Set<ActionItem>();

    public MeetingsDbContext(DbContextOptions<MeetingsDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("meetings");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MeetingsDbContext).Assembly);
        modelBuilder.ApplyRowVersionToAggregateRoots();
        base.OnModelCreating(modelBuilder);
    }
}

