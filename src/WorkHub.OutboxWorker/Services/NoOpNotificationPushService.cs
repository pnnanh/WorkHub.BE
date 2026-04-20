using System.Threading.Channels;
using Infrastructure.Realtime;

namespace WorkHub.OutboxWorker.Services;

internal sealed class NoOpNotificationPushService : INotificationPushService
{
    public Task SubscribeAsync(Guid userId, ChannelWriter<NotificationData> writer, CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }

    public Task PushToUserAsync(Guid userId, NotificationData notification, CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }

    public Task PushToUsersAsync(IEnumerable<Guid> userIds, NotificationData notification, CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
