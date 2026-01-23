using Microsoft.Extensions.Logging;

namespace Infrastructure.Caching;

/// <summary>
/// Implementation of cache invalidation service
/// </summary>
public sealed class CacheInvalidationService : ICacheInvalidationService
{
    private readonly ICacheService _cacheService;
    private readonly ILogger<CacheInvalidationService> _logger;

    public CacheInvalidationService(
        ICacheService cacheService,
        ILogger<CacheInvalidationService> logger)
    {
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task InvalidateUserCacheAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Invalidating cache for user {UserId}", userId);

        var keys = CacheKeys.GetUserKeys(userId);
        await InvalidateKeysAsync(keys, cancellationToken);
    }

    public async Task InvalidateOrganizationCacheAsync(Guid orgId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Invalidating cache for organization {OrgId}", orgId);

        var keys = CacheKeys.GetOrganizationKeys(orgId);
        await InvalidateKeysAsync(keys, cancellationToken);
    }

    public async Task InvalidateTeamCacheAsync(Guid teamId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Invalidating cache for team {TeamId}", teamId);

        var keys = CacheKeys.GetTeamKeys(teamId);
        await InvalidateKeysAsync(keys, cancellationToken);
    }

    public async Task InvalidateTaskCacheAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Invalidating cache for task {TaskId}", taskId);

        var keys = CacheKeys.GetTaskKeys(taskId);
        await InvalidateKeysAsync(keys, cancellationToken);
    }

    public async Task InvalidateMeetingCacheAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Invalidating cache for meeting {MeetingId}", meetingId);

        await _cacheService.RemoveAsync(CacheKeys.Meeting(meetingId), cancellationToken);
        await _cacheService.RemoveAsync(CacheKeys.MeetingAttendees(meetingId), cancellationToken);
        await _cacheService.RemoveByPrefixAsync($"meeting:{meetingId}:", cancellationToken);
        
        // Invalidate upcoming meetings cache for affected users
        await _cacheService.RemoveByPrefixAsync("meeting:upcoming:", cancellationToken);
    }

    public async Task InvalidateSearchCachesAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Invalidating all search caches");

        var patterns = new[]
        {
            "user:search:",
            "task:search:",
            "meeting:search:",
            "org:list:",
            "task:overdue:"
        };

        foreach (var pattern in patterns)
        {
            await _cacheService.RemoveByPrefixAsync(pattern, cancellationToken);
        }
    }

    public async Task InvalidateByPatternAsync(string pattern, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Invalidating cache by pattern: {Pattern}", pattern);

        await _cacheService.RemoveByPrefixAsync(pattern, cancellationToken);
    }

    private async Task InvalidateKeysAsync(string[] keys, CancellationToken cancellationToken)
    {
        foreach (var key in keys)
        {
            if (key.Contains('*'))
            {
                // Wildcard pattern - remove by prefix
                var prefix = key.Replace("*", "");
                await _cacheService.RemoveByPrefixAsync(prefix, cancellationToken);
            }
            else
            {
                // Exact key - remove directly
                await _cacheService.RemoveAsync(key, cancellationToken);
            }
        }
    }
}
