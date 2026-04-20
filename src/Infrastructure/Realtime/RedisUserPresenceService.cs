using Microsoft.Extensions.Logging;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using StackExchange.Redis;

namespace Infrastructure.Realtime;

/// <summary>
/// Redis-backed implementation of IUserPresenceService.
/// Stores explicit user presence status (Idle, DoNotDisturb, Online) with TTL.
/// Offline is the default when no status key exists.
/// </summary>
public sealed class RedisUserPresenceService : IUserPresenceService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IConnectionTracker _connectionTracker;
    private readonly ILogger<RedisUserPresenceService> _logger;

    private const int StatusExpirationHours = 8;

    public RedisUserPresenceService(
        IConnectionMultiplexer redis,
        IConnectionTracker connectionTracker,
        ILogger<RedisUserPresenceService> logger)
    {
        _redis = redis;
        _connectionTracker = connectionTracker;
        _logger = logger;
    }

    public async Task SetStatusAsync(string userId, UserPresenceStatus status, CancellationToken ct = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var key = GetStatusKey(userId);

            if (status == UserPresenceStatus.Offline)
            {
                await db.KeyDeleteAsync(key);
            }
            else
            {
                await db.StringSetAsync(
                    key,
                    status.ToString(),
                    TimeSpan.FromHours(StatusExpirationHours));
            }

            _logger.LogInformation("Set presence status for user {UserId} to {Status}", userId, status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set presence status for user {UserId}", userId);
            throw;
        }
    }

    public async Task<UserPresenceStatus> GetStatusAsync(string userId, CancellationToken ct = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var key = GetStatusKey(userId);
            var stored = await db.StringGetAsync(key);

            // If explicit status is set, return it
            if (stored.HasValue && Enum.TryParse<UserPresenceStatus>(stored.ToString(), out var explicitStatus))
            {
                return explicitStatus;
            }

            // Otherwise derive from connection state
            var isOnline = await _connectionTracker.IsUserOnlineAsync(userId, ct);
            return isOnline ? UserPresenceStatus.Online : UserPresenceStatus.Offline;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get presence status for user {UserId}", userId);
            return UserPresenceStatus.Offline;
        }
    }

    public async Task<Dictionary<string, UserPresenceStatus>> GetStatusesAsync(
        IEnumerable<string> userIds,
        CancellationToken ct = default)
    {
        var idList = userIds
            .Where(static id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (idList.Count == 0)
            return new Dictionary<string, UserPresenceStatus>(StringComparer.Ordinal);

        try
        {
            var db = _redis.GetDatabase();
            var keys = idList.Select(id => (RedisKey)GetStatusKey(id)).ToArray();
            var values = await db.StringGetAsync(keys);

            var onlineStatuses = await _connectionTracker.GetOnlineStatusesAsync(idList, ct);

            var result = new Dictionary<string, UserPresenceStatus>(idList.Count, StringComparer.Ordinal);
            for (var i = 0; i < idList.Count; i++)
            {
                var userId = idList[i];
                var stored = values[i];

                if (stored.HasValue && Enum.TryParse<UserPresenceStatus>(stored.ToString(), out var explicitStatus))
                {
                    result[userId] = explicitStatus;
                }
                else
                {
                    var isOnline = onlineStatuses.TryGetValue(userId, out var online) && online;
                    result[userId] = isOnline ? UserPresenceStatus.Online : UserPresenceStatus.Offline;
                }
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get presence statuses in batch");
            return idList.ToDictionary(
                static id => id,
                static _ => UserPresenceStatus.Offline,
                StringComparer.Ordinal);
        }
    }

    private static string GetStatusKey(string userId) => $"presence:user:{userId}:status";
}
