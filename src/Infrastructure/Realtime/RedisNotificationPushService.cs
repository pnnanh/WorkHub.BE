using System.Threading.Channels;
using System.Text.Json;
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

    // Local subscribers (this server instance only)
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, List<ChannelWriter<NotificationData>>>
        _localSubscriptions = new();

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
        try
        {
            // Add to local subscriptions
            _localSubscriptions.AddOrUpdate(
                userId,
                _ => new List<ChannelWriter<NotificationData>> { writer },
                (_, list) =>
                {
                    list.Add(writer);
                    return list;
                });

            // Subscribe to Redis Pub/Sub for this user
            var subscriber = _redis.GetSubscriber();
            var channel = GetNotificationChannel(userId);

            await subscriber.SubscribeAsync(
                RedisChannel.Literal(channel),
                async (redisChannel, message) =>
                {
                    try
                    {
                        var notification = JsonSerializer.Deserialize<NotificationData>(message.ToString());
                        if (notification != null)
                        {
                            await writer.WriteAsync(notification, ct);
                            
                            _logger.LogDebug(
                                "Pushed notification {NotificationId} to user {UserId} via Redis",
                                notification.Id, userId);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex,
                            "Error processing Redis notification for user {UserId}",
                            userId);
                    }
                });

            _logger.LogInformation(
                "User {UserId} subscribed to notifications (Redis Pub/Sub)",
                userId);

            // Cleanup on cancellation
            ct.Register(() =>
            {
                CleanupSubscription(userId, writer);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to subscribe user {UserId} to notifications",
                userId);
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
            // 1. Publish to Redis (for other server instances)
            var subscriber = _redis.GetSubscriber();
            var channel = GetNotificationChannel(userId);
            var message = JsonSerializer.Serialize(notification);

            await subscriber.PublishAsync(RedisChannel.Literal(channel), message);

            _logger.LogInformation(
                "Published notification {NotificationId} to Redis for user {UserId}",
                notification.Id, userId);

            // 2. Push to local subscribers (this server)
            if (_localSubscriptions.TryGetValue(userId, out var writers))
            {
                foreach (var writer in writers.ToList()) // ToList to avoid modification during iteration
                {
                    try
                    {
                        await writer.WriteAsync(notification, ct);
                        
                        _logger.LogDebug(
                            "Pushed notification {NotificationId} to local subscriber for user {UserId}",
                            notification.Id, userId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex,
                            "Failed to write to local channel for user {UserId}, removing writer",
                            userId);

                        // Remove failed writer
                        writers.Remove(writer);
                    }
                }
            }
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
        var tasks = userIds.Select(userId =>
            PushToUserAsync(userId, notification, ct));

        await Task.WhenAll(tasks);

        _logger.LogInformation(
            "Pushed notification {NotificationId} to {UserCount} users",
            notification.Id, userIds.Count());
    }

    private void CleanupSubscription(Guid userId, ChannelWriter<NotificationData> writer)
    {
        try
        {
            if (_localSubscriptions.TryGetValue(userId, out var writers))
            {
                writers.Remove(writer);

                if (writers.Count == 0)
                {
                    _localSubscriptions.TryRemove(userId, out _);
                    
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

    private static string GetNotificationChannel(Guid userId)
    {
        return $"notifications:{userId}";
    }
}

