using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using Teams.Application;
using Teams.Domain.Entities;
using TeamAggregate = Teams.Domain.Aggregates.Team;

namespace Teams.Infrastructure.EF;

public sealed class TeamsDbContext : DbContext, ITeamsUnitOfWork
{
    private readonly IOrganizationContext _organizationContext;

    public DbSet<TeamAggregate> Teams => Set<TeamAggregate>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();

    public Guid? CurrentOrganizationId => _organizationContext.OrganizationId;

    public bool HasOrganizationContext => _organizationContext.HasOrganizationContext;

    public TeamsDbContext(
        DbContextOptions<TeamsDbContext> options,
        IOrganizationContext organizationContext) : base(options)
    {
        _organizationContext = organizationContext;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("teams");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TeamsDbContext).Assembly);
        modelBuilder.ApplyRowVersionToAggregateRoots();
        modelBuilder.ApplyOrganizationQueryFilters(this);
        base.OnModelCreating(modelBuilder);
    }
}
