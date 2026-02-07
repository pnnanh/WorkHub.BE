using Microsoft.EntityFrameworkCore;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using Notifications.Infrastructure.EF;
using NotificationAggregate = Notifications.Domain.Aggregates.Notification;

namespace Notifications.Infrastructure.Repositories;

public sealed class NotificationRepository : INotificationRepository
{
    private readonly NotificationsDbContext _context;

    public NotificationRepository(NotificationsDbContext context)
    {
        _context = context;
    }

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
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Notifications
            .Where(n => n.UserId == userId);

        if (onlyUnread)
        {
            query = query.Where(n => !n.IsRead);
        }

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

    public async System.Threading.Tasks.Task AddAsync(
        NotificationAggregate notification,
        CancellationToken cancellationToken = default)
    {
        await _context.Notifications.AddAsync(notification, cancellationToken);
    }

    public System.Threading.Tasks.Task UpdateAsync(
        NotificationAggregate notification,
        CancellationToken cancellationToken = default)
    {
        _context.Notifications.Update(notification);
        return System.Threading.Tasks.Task.CompletedTask;
    }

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
                        .ExecuteDeleteAsync(cancellationToken);
                }
            }
