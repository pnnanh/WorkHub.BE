using Microsoft.Extensions.Logging;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;

namespace Infrastructure.Services;

/// <summary>
/// Composite implementation of <see cref="IResourcePermissionService"/> that combines role-based
/// (organization admin/owner) and ownership-based authorization.
/// Fail-closed: unknown resource types default to denied.
/// </summary>
public sealed class ResourcePermissionService : IResourcePermissionService
{
    private readonly IOrganizationMembershipIntegrationService _orgMembership;
    private readonly IEntityAccessChecker _entityAccessChecker;
    private readonly ILogger<ResourcePermissionService> _logger;

    public ResourcePermissionService(
        IOrganizationMembershipIntegrationService orgMembership,
        IEntityAccessChecker entityAccessChecker,
        ILogger<ResourcePermissionService> logger)
    {
        _orgMembership = orgMembership;
        _entityAccessChecker = entityAccessChecker;
        _logger = logger;
    }

    public async Task<bool> HasPermissionAsync(
        Guid userId,
        Guid organizationId,
        string permission,
        CancellationToken cancellationToken = default)
    {
        // Admin and Owner roles have all permissions within the organization
        var isAdminOrOwner = await _orgMembership.IsUserOrgAdminOrOwnerAsync(
            organizationId, userId, cancellationToken);

        if (isAdminOrOwner)
            return true;

        // Members have read permissions on all resources they belong to
        var isReadPermission = permission.EndsWith(":read", StringComparison.OrdinalIgnoreCase);
        if (isReadPermission)
        {
            return await _orgMembership.IsUserMemberOfOrganizationAsync(
                organizationId, userId, cancellationToken);
        }

        // For non-read permissions, regular members only have access to resources they own
        _logger.LogDebug(
            "User {UserId} denied {Permission} in org {OrganizationId} — not admin/owner",
            userId, permission, organizationId);

        return false;
    }

    public async Task<bool> IsResourceOwnerAsync(
        Guid userId,
        Guid resourceId,
        string resourceType,
        CancellationToken cancellationToken = default)
    {
        // Delegate to the module's own access checker which knows resource ownership
        return await _entityAccessChecker.CanAccessEntityAsync(userId, resourceType, resourceId, cancellationToken);
    }

    public async Task<bool> HasPermissionOrIsOwnerAsync(
        Guid userId,
        Guid organizationId,
        string permission,
        Guid resourceId,
        string resourceType,
        CancellationToken cancellationToken = default)
    {
        var hasPermission = await HasPermissionAsync(userId, organizationId, permission, cancellationToken);
        if (hasPermission)
            return true;

        return await IsResourceOwnerAsync(userId, resourceId, resourceType, cancellationToken);
    }
}
