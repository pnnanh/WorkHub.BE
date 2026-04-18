using Infrastructure.Caching;
using SharedKernel.Caching;
using SharedKernel.Interfaces;

namespace Infrastructure.Services;

public sealed class PermissionCacheInvalidationService : IPermissionCacheInvalidationService
{
    private readonly ICacheService _cacheService;

    public PermissionCacheInvalidationService(ICacheService cacheService)
    {
        _cacheService = cacheService;
    }

    public Task InvalidateUserPermissionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.AuthPermissions(userId);
        return _cacheService.RemoveAsync(cacheKey, cancellationToken);
    }
}
