namespace Infrastructure.Caching;

/// <summary>
/// Service for cache invalidation operations
/// </summary>
public interface ICacheInvalidationService
{
    /// <summary>Invalidate all cache entries for a user</summary>
    Task InvalidateUserCacheAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Invalidate all cache entries for an organization</summary>
    Task InvalidateOrganizationCacheAsync(Guid orgId, CancellationToken cancellationToken = default);

    /// <summary>Invalidate all cache entries for a team</summary>
    Task InvalidateTeamCacheAsync(Guid teamId, CancellationToken cancellationToken = default);

    /// <summary>Invalidate all cache entries for a task</summary>
    Task InvalidateTaskCacheAsync(Guid taskId, CancellationToken cancellationToken = default);

    /// <summary>Invalidate all cache entries for a meeting</summary>
    Task InvalidateMeetingCacheAsync(Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Invalidate search and list caches</summary>
    Task InvalidateSearchCachesAsync(CancellationToken cancellationToken = default);

    /// <summary>Invalidate cache by pattern</summary>
    Task InvalidateByPatternAsync(string pattern, CancellationToken cancellationToken = default);
}
