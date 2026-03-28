using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using Teams.Application;
using Teams.Domain.Entities;
using TeamAggregate = Teams.Domain.Aggregates.Team;

namespace Teams.Infrastructure.EF;

public sealed class TeamsDbContext : DbContext, ITeamsUnitOfWork
{
    public DbSet<TeamAggregate> Teams => Set<TeamAggregate>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();

    public TeamsDbContext(DbContextOptions<TeamsDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("teams");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TeamsDbContext).Assembly);
        modelBuilder.ApplyRowVersionToAggregateRoots();
        base.OnModelCreating(modelBuilder);
    }
}
