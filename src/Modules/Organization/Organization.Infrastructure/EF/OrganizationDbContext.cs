using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using Organization.Domain.Entities;
using SharedKernel.Interfaces;
using OrganizationAggregate = Organization.Domain.Aggregates.Organization;

namespace Organization.Infrastructure.EF;

public sealed class OrganizationDbContext : DbContext, IUnitOfWork
{
    public DbSet<OrganizationAggregate> Organizations => Set<OrganizationAggregate>();
    public DbSet<OrganizationMember> OrganizationMembers => Set<OrganizationMember>();

    public OrganizationDbContext(DbContextOptions<OrganizationDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("organization");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrganizationDbContext).Assembly);
        modelBuilder.ApplyRowVersionToAggregateRoots();
        base.OnModelCreating(modelBuilder);
    }
}
