using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using Tasks.Application;
using Tasks.Domain.Entities;
using TaskAggregate = Tasks.Domain.Aggregates.Task;

namespace Tasks.Infrastructure.EF;

public sealed class TasksDbContext : DbContext, ITasksUnitOfWork
{
    private readonly IOrganizationContext _organizationContext;

    public DbSet<TaskAggregate> Tasks => Set<TaskAggregate>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<TaskComment> TaskComments => Set<TaskComment>();
    public DbSet<TaskLabel> TaskLabels => Set<TaskLabel>();
    public DbSet<TaskDependency> TaskDependencies => Set<TaskDependency>();

    public Guid? CurrentOrganizationId => _organizationContext.OrganizationId;

    public bool HasOrganizationContext => _organizationContext.HasOrganizationContext;

    public TasksDbContext(
        DbContextOptions<TasksDbContext> options,
        IOrganizationContext organizationContext) : base(options)
    {
        _organizationContext = organizationContext;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("tasks");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TasksDbContext).Assembly);
        modelBuilder.ApplyRowVersionToAggregateRoots();
        modelBuilder.ApplyOrganizationQueryFilters(this);
        base.OnModelCreating(modelBuilder);
    }
}


