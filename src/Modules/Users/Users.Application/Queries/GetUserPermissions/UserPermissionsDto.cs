namespace Users.Application.Queries.GetUserPermissions;

/// <summary>
/// The effective permissions for the authenticated user derived from their assigned roles.
/// </summary>
public sealed record UserPermissionsDto(
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);
