using BuildingBlocks.Persistence;
using Meetings.Application;
using Meetings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using MeetingAggregate = Meetings.Domain.Aggregates.Meeting;

namespace Meetings.Infrastructure.EF;

public sealed class MeetingsDbContext : DbContext, IMeetingsUnitOfWork
{
    private readonly IOrganizationContext _organizationContext;

    public Guid? CurrentOrganizationId => _organizationContext.OrganizationId;
    public bool HasOrganizationContext => _organizationContext.HasOrganizationContext;

    public DbSet<MeetingAggregate> Meetings => Set<MeetingAggregate>();
    public DbSet<MeetingAttendee> MeetingAttendees => Set<MeetingAttendee>();
    public DbSet<AgendaItem> AgendaItems => Set<AgendaItem>();
    public DbSet<ActionItem> ActionItems => Set<ActionItem>();

    public MeetingsDbContext(DbContextOptions<MeetingsDbContext> options, IOrganizationContext organizationContext) : base(options)
    {
        _organizationContext = organizationContext;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("meetings");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MeetingsDbContext).Assembly);
        modelBuilder.ApplyRowVersionToAggregateRoots();
        modelBuilder.ApplyOrganizationQueryFilters(this);
        base.OnModelCreating(modelBuilder);
    }
}

