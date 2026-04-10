using Notifications.Application.Queries.GetNotificationSettings;

namespace Notifications.Application.ReadStores;

public interface INotificationSettingsStore
{
    Task<NotificationSettingsDto> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    Task SetAsync(NotificationSettingsDto settings, CancellationToken cancellationToken = default);
}
