using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Notifications.Application.Queries.GetNotificationSettings;
using Notifications.Application.ReadStores;

namespace Notifications.Infrastructure.ReadStores;

public sealed class NotificationSettingsStore : INotificationSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private const string KeyPrefix = "notifications:settings:";

    private readonly IDistributedCache _cache;

    public NotificationSettingsStore(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<NotificationSettingsDto> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var key = GetKey(userId);
        var json = await _cache.GetStringAsync(key, cancellationToken);

        if (string.IsNullOrWhiteSpace(json))
            return Default(userId);

        var dto = JsonSerializer.Deserialize<NotificationSettingsDto>(json, JsonOptions);
        return dto ?? Default(userId);
    }

    public async Task SetAsync(NotificationSettingsDto settings, CancellationToken cancellationToken = default)
    {
        var key = GetKey(settings.UserId);
        var json = JsonSerializer.Serialize(settings, JsonOptions);

        var options = new DistributedCacheEntryOptions
        {
            SlidingExpiration = TimeSpan.FromDays(30)
        };

        await _cache.SetStringAsync(key, json, options, cancellationToken);
    }

    private static string GetKey(Guid userId) => $"{KeyPrefix}{userId:N}";

    private static NotificationSettingsDto Default(Guid userId) => new(
        UserId: userId,
        EmailNotifications: true,
        PushNotifications: true,
        TaskAssignments: true,
        MeetingInvites: true,
        Comments: true,
        Mentions: true);
}
