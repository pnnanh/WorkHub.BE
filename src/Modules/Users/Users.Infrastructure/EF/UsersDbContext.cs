using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using Users.Application;
using Users.Domain.Aggregates;

namespace Users.Infrastructure.EF;

public class UsersDbContext : DbContext, IUsersUnitOfWork
{
    public DbSet<User> Users => Set<User>();

    public UsersDbContext(DbContextOptions<UsersDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("users");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(UsersDbContext).Assembly);
        modelBuilder.ApplyRowVersionToAggregateRoots();
        base.OnModelCreating(modelBuilder);
    }
}
