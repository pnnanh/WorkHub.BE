using Chat.Application.Services;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Chat.Infrastructure.Services;

/// <summary>
/// Redis-backed implementation of <see cref="IChatSequenceService"/>.
/// Uses INCR command to provide atomic, monotonically increasing per-room sequence numbers
/// that are unique across all nodes.
/// </summary>
public sealed class RedisChatSequenceService : IChatSequenceService
{
    private const string KeyPrefix = "chat:seq:";
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisChatSequenceService> _logger;

    public RedisChatSequenceService(
        IConnectionMultiplexer redis,
        ILogger<RedisChatSequenceService> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task<long> NextSequenceAsync(Guid roomId, CancellationToken cancellationToken = default)
    {
        var key = $"{KeyPrefix}{roomId:N}";
        var db = _redis.GetDatabase();

        var sequence = await db.StringIncrementAsync(key);

        _logger.LogDebug(
            "Assigned sequence number {Sequence} to room {RoomId}",
            sequence, roomId);

        return sequence;
    }
}
