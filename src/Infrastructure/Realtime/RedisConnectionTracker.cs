using StackExchange.Redis;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Realtime;

/// <summary>
/// Interface for tracking SignalR connections per user
/// </summary>
public interface IConnectionTracker
{
    Task AddConnectionAsync(string userId, string connectionId, CancellationToken ct = default);
    Task RemoveConnectionAsync(string userId, string connectionId, CancellationToken ct = default);
    Task<List<string>> GetConnectionsAsync(string userId, CancellationToken ct = default);
    Task<bool> IsUserOnlineAsync(string userId, CancellationToken ct = default);
    Task<Dictionary<string, int>> GetOnlineUsersCountAsync(CancellationToken ct = default);
    Task<List<string>> GetAllOnlineUserIdsAsync(CancellationToken ct = default);
}

/// <summary>
/// Redis-based connection tracker for SignalR
/// Tracks user connections across multiple server instances
/// </summary>
public sealed class RedisConnectionTracker : IConnectionTracker
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisConnectionTracker> _logger;

    private const string OnlineUsersSetKey = "signalr:online-users";
    private const int ConnectionExpirationHours = 24;

    public RedisConnectionTracker(
        IConnectionMultiplexer redis,
        ILogger<RedisConnectionTracker> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task AddConnectionAsync(
        string userId,
        string connectionId,
        CancellationToken ct = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var userConnectionsKey = GetUserConnectionsKey(userId);

            // Add connection to user's set
            await db.SetAddAsync(userConnectionsKey, connectionId);

            // Set expiration on the key
            await db.KeyExpireAsync(
                userConnectionsKey,
                TimeSpan.FromHours(ConnectionExpirationHours));

            // Add user to online users set
            await db.SetAddAsync(OnlineUsersSetKey, userId);

            _logger.LogInformation(
                "Added connection {ConnectionId} for user {UserId}",
                connectionId, userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to add connection {ConnectionId} for user {UserId}",
                connectionId, userId);
            throw;
        }
    }

    public async Task RemoveConnectionAsync(
        string userId,
        string connectionId,
        CancellationToken ct = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var userConnectionsKey = GetUserConnectionsKey(userId);

            // Remove connection from user's set
            await db.SetRemoveAsync(userConnectionsKey, connectionId);

            // Check if user has any remaining connections
            var connectionCount = await db.SetLengthAsync(userConnectionsKey);

            if (connectionCount == 0)
            {
                // Remove user from online users set
                await db.SetRemoveAsync(OnlineUsersSetKey, userId);

                // Delete the empty key
                await db.KeyDeleteAsync(userConnectionsKey);

                _logger.LogInformation(
                    "User {UserId} is now offline (no connections remaining)",
                    userId);
            }
            else
            {
                _logger.LogInformation(
                    "Removed connection {ConnectionId} for user {UserId} ({ConnectionCount} remaining)",
                    connectionId, userId, connectionCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to remove connection {ConnectionId} for user {UserId}",
                connectionId, userId);
            throw;
        }
    }

    public async Task<List<string>> GetConnectionsAsync(
        string userId,
        CancellationToken ct = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var userConnectionsKey = GetUserConnectionsKey(userId);

            var connections = await db.SetMembersAsync(userConnectionsKey);

            return connections
                .Select(c => c.ToString())
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to get connections for user {UserId}",
                userId);
            return new List<string>();
        }
    }

    public async Task<bool> IsUserOnlineAsync(
        string userId,
        CancellationToken ct = default)
    {
        try
        {
            var connections = await GetConnectionsAsync(userId, ct);
            return connections.Any();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to check online status for user {UserId}",
                userId);
            return false;
        }
    }

    public async Task<Dictionary<string, int>> GetOnlineUsersCountAsync(
        CancellationToken ct = default)
    {
        try
        {
            var db = _redis.GetDatabase();

            // Get total online users
            var totalCount = await db.SetLengthAsync(OnlineUsersSetKey);

            return new Dictionary<string, int>
            {
                { "total", (int)totalCount }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get online users count");
            return new Dictionary<string, int> { { "total", 0 } };
        }
    }

    public async Task<List<string>> GetAllOnlineUserIdsAsync(
        CancellationToken ct = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var userIds = await db.SetMembersAsync(OnlineUsersSetKey);

            return userIds
                .Select(u => u.ToString())
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get all online user IDs");
            return new List<string>();
        }
    }

    private static string GetUserConnectionsKey(string userId)
    {
        return $"signalr:user:{userId}:connections";
    }
}
