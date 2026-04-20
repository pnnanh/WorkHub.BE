namespace SharedKernel.Authorization;

/// <summary>
/// Provides resource-level permission checks, combining role-based and ownership-based authorization.
/// </summary>
/// <remarks>
/// Define the interface in SharedKernel; implement in the module's Infrastructure; consume via DI in Application.
/// The implementation queries organization/team membership and resource ownership to determine access.
/// </remarks>
public interface IResourcePermissionService
{
    /// <summary>
    /// Returns true if the given user has the specified permission for a resource inside an organization.
    /// </summary>
    /// <param name="userId">The ID of the requesting user.</param>
    /// <param name="organizationId">The organization that owns the resource.</param>
    /// <param name="permission">One of the constants from <see cref="Permissions"/>.</param>
    /// <param name="cancellationToken">Propagation token for cancellation.</param>
    Task<bool> HasPermissionAsync(
        Guid userId,
        Guid organizationId,
        string permission,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns true if the given user is the owner/creator of the specified resource.
    /// </summary>
    /// <param name="userId">The ID of the requesting user.</param>
    /// <param name="resourceId">The unique identifier of the resource.</param>
    /// <param name="resourceType">A discriminator string identifying the resource kind (e.g. "Task", "Meeting").</param>
    /// <param name="cancellationToken">Propagation token for cancellation.</param>
    Task<bool> IsResourceOwnerAsync(
        Guid userId,
        Guid resourceId,
        string resourceType,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Combined check: passes if the user has the permission OR is the resource owner.
    /// </summary>
    Task<bool> HasPermissionOrIsOwnerAsync(
        Guid userId,
        Guid organizationId,
        string permission,
        Guid resourceId,
        string resourceType,
        CancellationToken cancellationToken = default);
}
