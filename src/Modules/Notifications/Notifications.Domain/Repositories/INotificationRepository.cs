using Notifications.Domain.Aggregates;
using SharedKernel.Domain.Enums;

namespace Notifications.Domain.Repositories;

public interface INotificationRepository
{
    System.Threading.Tasks.Task<Notification?> GetByIdAsync(NotificationId id, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<Notification>> GetByUserIdAsync(Guid userId, bool onlyUnread, NotificationType? type, int pageSize, int pageNumber, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<Notification>> GetUnreadByUserIdAsync(Guid userId, int pageNumber = 1, int pageSize = 50, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task AddAsync(Notification notification, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task UpdateAsync(Notification notification, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task DeleteAsync(Notification notification, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<int> ClearOldReadNotificationsAsync(Guid userId, DateTime cutoffDate, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<int> DeleteExpiredNotificationsAsync(DateTime cutoffDate, CancellationToken cancellationToken = default);
}

