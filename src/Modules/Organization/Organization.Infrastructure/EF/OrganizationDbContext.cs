using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using Organization.Application;
using Organization.Domain.Entities;
using SharedKernel.Interfaces;
using OrganizationAggregate = Organization.Domain.Aggregates.Organization;

namespace Organization.Infrastructure.EF;

public sealed class OrganizationDbContext : DbContext, IOrganizationUnitOfWork
{
    public DbSet<OrganizationAggregate> Organizations => Set<OrganizationAggregate>();
    public DbSet<OrganizationMember> OrganizationMembers => Set<OrganizationMember>();
    public DbSet<Invitation> Invitations => Set<Invitation>();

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
