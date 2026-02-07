namespace Infrastructure.Caching;

/// <summary>
/// No-op cache invalidation publisher used when Redis is not available
/// </summary>
public sealed class NoOpCacheInvalidationPublisher : ICacheInvalidationPublisher
{
    public Task InvalidateAsync(string pattern, CancellationToken ct = default)
        => Task.CompletedTask;

    public Task InvalidateTagAsync(string tag, CancellationToken ct = default)
        => Task.CompletedTask;
}
