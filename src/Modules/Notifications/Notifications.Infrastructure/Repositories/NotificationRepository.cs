using Microsoft.EntityFrameworkCore;
using BuildingBlocks.Persistence;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using Notifications.Infrastructure.EF;
using SharedKernel.Domain.Enums;
using NotificationAggregate = Notifications.Domain.Aggregates.Notification;

namespace Notifications.Infrastructure.Repositories;

public sealed class NotificationRepository : EfRepositoryBase<NotificationAggregate, NotificationsDbContext>, INotificationRepository
{
    public NotificationRepository(NotificationsDbContext context) : base(context) { }

    public async System.Threading.Tasks.Task<NotificationAggregate?> GetByIdAsync(
        NotificationId id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<NotificationAggregate>> GetByUserIdAsync(
        Guid userId,
        bool onlyUnread,
        NotificationType? type,
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Notifications
            .Where(n => n.UserId == userId);

        if (onlyUnread)
            query = query.Where(n => !n.IsRead);

        if (type.HasValue)
            query = query.Where(n => n.Type == type.Value);

        return await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .CountAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<NotificationAggregate>> GetUnreadByUserIdAsync(
        Guid userId,
        int pageNumber = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .OrderByDescending(n => n.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public System.Threading.Tasks.Task AddAsync(
        NotificationAggregate notification,
        CancellationToken cancellationToken = default)
        => AddEntityAsync(notification, cancellationToken);

    public System.Threading.Tasks.Task UpdateAsync(
        NotificationAggregate notification,
        CancellationToken cancellationToken = default)
        => UpdateEntityAsync(notification);

    public System.Threading.Tasks.Task DeleteAsync(
        NotificationAggregate notification,
        CancellationToken cancellationToken = default)
    {
        _context.Notifications.Remove(notification);
        return System.Threading.Tasks.Task.CompletedTask;
    }

    public async System.Threading.Tasks.Task MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(n => n.IsRead, true)
                    .SetProperty(n => n.ReadAt, DateTime.UtcNow),
                cancellationToken);
    }

    public async System.Threading.Tasks.Task<int> ClearOldReadNotificationsAsync(
        Guid userId,
        DateTime cutoffDate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .Where(n => n.UserId == userId && n.IsRead && n.CreatedAt < cutoffDate)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(n => n.IsDeleted, true)
                    .SetProperty(n => n.DeletedAt, DateTime.UtcNow),
                cancellationToken);
    }

    public async System.Threading.Tasks.Task<int> DeleteExpiredNotificationsAsync(
        DateTime cutoffDate,
        CancellationToken cancellationToken = default)
    {
        // Physically delete soft-deleted notifications older than cutoff
        return await _context.Notifications
            .IgnoreQueryFilters()
            .Where(n => n.IsDeleted && n.DeletedAt < cutoffDate)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
