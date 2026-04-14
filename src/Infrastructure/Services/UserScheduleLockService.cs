using SharedKernel.Interfaces;
using StackExchange.Redis;
using System.Collections.Concurrent;

namespace Infrastructure.Services;

public sealed class UserScheduleLockService : IUserScheduleLockService
{
    private readonly IConnectionMultiplexer? _redis;
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> LocalLocks = new();

    private const string ReleaseScript = @"
if redis.call('GET', KEYS[1]) == ARGV[1] then
    return redis.call('DEL', KEYS[1])
else
    return 0
end";

    public UserScheduleLockService(IConnectionMultiplexer? redis = null)
    {
        _redis = redis;
    }

    public async Task<IAsyncDisposable?> TryAcquireAsync(
        Guid userId,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        var lockKey = $"schedule:lock:user:{userId:N}";

        if (_redis is not null)
        {
            var token = Guid.NewGuid().ToString("N");
            var db = _redis.GetDatabase();
            var acquired = await db.StringSetAsync(lockKey, token, ttl, when: When.NotExists);
            if (!acquired)
            {
                return null;
            }

            return new RedisLockHandle(db, lockKey, token);
        }

        var semaphore = LocalLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));
        var acquiredLocal = await semaphore.WaitAsync(TimeSpan.FromSeconds(2), cancellationToken);
        if (!acquiredLocal)
        {
            return null;
        }

        return new InMemoryLockHandle(semaphore);
    }

    private sealed class RedisLockHandle : IAsyncDisposable
    {
        private readonly IDatabase _db;
        private readonly string _key;
        private readonly string _token;
        private bool _disposed;

        public RedisLockHandle(IDatabase db, string key, string token)
        {
            _db = db;
            _key = key;
            _token = token;
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            await _db.ScriptEvaluateAsync(
                ReleaseScript,
                new RedisKey[] { _key },
                new RedisValue[] { _token });
        }
    }

    private sealed class InMemoryLockHandle : IAsyncDisposable
    {
        private readonly SemaphoreSlim _semaphore;
        private bool _disposed;

        public InMemoryLockHandle(SemaphoreSlim semaphore)
        {
            _semaphore = semaphore;
        }

        public ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return ValueTask.CompletedTask;
            }

            _disposed = true;
            _semaphore.Release();
            return ValueTask.CompletedTask;
        }
    }
}
