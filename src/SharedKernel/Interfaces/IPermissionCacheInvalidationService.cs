namespace SharedKernel.Interfaces;

public interface IPermissionCacheInvalidationService
{
    Task InvalidateUserPermissionsAsync(Guid userId, CancellationToken cancellationToken = default);
}
