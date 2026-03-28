using System.Threading.Channels;
using System.Text.Json;
using System.Collections.Concurrent;
using StackExchange.Redis;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Realtime;

/// <summary>
/// Service for pushing notifications to users via Server-Sent Events (SSE)
/// </summary>
public interface INotificationPushService
{
    Task SubscribeAsync(
        Guid userId,
        ChannelWriter<NotificationData> writer,
        CancellationToken ct = default);

    Task PushToUserAsync(
        Guid userId,
        NotificationData notification,
        CancellationToken ct = default);

    Task PushToUsersAsync(
        IEnumerable<Guid> userIds,
        NotificationData notification,
        CancellationToken ct = default);
}

/// <summary>
/// Redis Pub/Sub based notification push service
/// Supports horizontal scaling across multiple server instances
/// </summary>
public sealed class RedisNotificationPushService : INotificationPushService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisNotificationPushService> _logger;

    // Local subscribers (this server instance only): user -> writerId -> writer.
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, ChannelWriter<NotificationData>>> _localSubscriptions = new();

    // Tracks which users have active Redis subscriptions on this server instance.
    private readonly ConcurrentDictionary<Guid, byte> _redisSubscribedUsers = new();

    public RedisNotificationPushService(
        IConnectionMultiplexer redis,
        ILogger<RedisNotificationPushService> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task SubscribeAsync(
        Guid userId,
        ChannelWriter<NotificationData> writer,
        CancellationToken ct = default)
    {
        var writerId = Guid.NewGuid().ToString("N");

        try
        {
            var writers = _localSubscriptions.GetOrAdd(
                userId,
                _ => new ConcurrentDictionary<string, ChannelWriter<NotificationData>>());

            writers[writerId] = writer;

            if (_redisSubscribedUsers.TryAdd(userId, 1))
            {
                var subscriber = _redis.GetSubscriber();
                var channel = GetNotificationChannel(userId);

                await subscriber.SubscribeAsync(
                    RedisChannel.Literal(channel),
                    async (redisChannel, message) =>
                    {
                        try
                        {
                            var notification = JsonSerializer.Deserialize<NotificationData>(message.ToString());
                            if (notification == null)
                            {
                                return;
                            }

                            if (!_localSubscriptions.TryGetValue(userId, out var currentWriters))
                            {
                                return;
                            }

                            foreach (var entry in currentWriters.ToArray())
                            {
                                try
                                {
                                    if (!entry.Value.TryWrite(notification))
                                    {
                                        await entry.Value.WriteAsync(notification, CancellationToken.None);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogWarning(ex,
                                        "Failed to deliver Redis notification to local writer {WriterId} for user {UserId}",
                                        entry.Key,
                                        userId);

                                    currentWriters.TryRemove(entry.Key, out _);
                                }
                            }

                            _logger.LogDebug(
                                "Pushed notification {NotificationId} to user {UserId} via Redis",
                                notification.Id,
                                userId);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex,
                                "Error processing Redis notification for user {UserId}",
                                userId);
                        }
                    });
            }

            _logger.LogInformation(
                "User {UserId} subscribed to notifications (Redis Pub/Sub)",
                userId);

            // Cleanup on cancellation
            ct.Register(() =>
            {
                CleanupSubscription(userId, writerId);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to subscribe user {UserId} to notifications",
                userId);

            if (_localSubscriptions.TryGetValue(userId, out var writers))
            {
                writers.TryRemove(writerId, out _);
            }

            throw;
        }
    }

    public async Task PushToUserAsync(
        Guid userId,
        NotificationData notification,
        CancellationToken ct = default)
    {
        try
        {
            var message = JsonSerializer.Serialize(notification);
            await PublishToUserChannelAsync(userId, message);

            _logger.LogInformation(
                "Published notification {NotificationId} to Redis for user {UserId}",
                notification.Id, userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to push notification {NotificationId} to user {UserId}",
                notification.Id, userId);
            throw;
        }
    }

    public async Task PushToUsersAsync(
        IEnumerable<Guid> userIds,
        NotificationData notification,
        CancellationToken ct = default)
    {
        var message = JsonSerializer.Serialize(notification);
        var userIdList = userIds as IList<Guid> ?? userIds.ToList();

        if (userIdList.Count == 0)
        {
            return;
        }

        var db = _redis.GetDatabase();
        var batch = db.CreateBatch();
        var tasks = new List<Task<RedisResult>>(userIdList.Count);

        foreach (var userId in userIdList)
        {
            tasks.Add(batch.ExecuteAsync("PUBLISH", GetNotificationChannel(userId), message));
        }

        batch.Execute();
        await Task.WhenAll(tasks);

        _logger.LogInformation(
            "Pushed notification {NotificationId} to {UserCount} users",
            notification.Id, userIdList.Count);
    }

    private void CleanupSubscription(Guid userId, string writerId)
    {
        try
        {
            if (_localSubscriptions.TryGetValue(userId, out var writers))
            {
                writers.TryRemove(writerId, out _);

                if (writers.Count == 0)
                {
                    _localSubscriptions.TryRemove(userId, out _);

                    if (_redisSubscribedUsers.TryRemove(userId, out _))
                    {
                        var subscriber = _redis.GetSubscriber();
                        _ = subscriber.UnsubscribeAsync(RedisChannel.Literal(GetNotificationChannel(userId)));
                    }
                    
                    _logger.LogInformation(
                        "User {UserId} unsubscribed from notifications (no more connections)",
                        userId);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error cleaning up subscription for user {UserId}",
                userId);
        }
    }

    private async Task PublishToUserChannelAsync(Guid userId, string serializedNotification)
    {
        var subscriber = _redis.GetSubscriber();
        var channel = GetNotificationChannel(userId);
        await subscriber.PublishAsync(RedisChannel.Literal(channel), serializedNotification);
    }

    private static string GetNotificationChannel(Guid userId)
    {
        return $"notifications:{userId}";
    }
}

