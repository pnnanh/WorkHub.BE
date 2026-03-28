using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using Notifications.Application;
using SharedKernel.Interfaces;
using NotificationAggregate = Notifications.Domain.Aggregates.Notification;

namespace Notifications.Infrastructure.EF;

public sealed class NotificationsDbContext : DbContext, INotificationsUnitOfWork
{
    public DbSet<NotificationAggregate> Notifications => Set<NotificationAggregate>();

    public NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("notifications");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NotificationsDbContext).Assembly);
        modelBuilder.ApplyRowVersionToAggregateRoots();
        base.OnModelCreating(modelBuilder);
    }
}
