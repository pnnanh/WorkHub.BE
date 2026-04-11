using Notifications.Application.Queries.GetNotifications;
using Notifications.Application.Queries.GetNotificationStatistics;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.ReadStores;

public interface INotificationReadStore
{
    Task<List<NotificationDto>> GetByUserAsync(
        Guid userId,
        bool onlyUnread,
        NotificationType? type,
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<NotificationStatisticsDto> GetStatisticsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
