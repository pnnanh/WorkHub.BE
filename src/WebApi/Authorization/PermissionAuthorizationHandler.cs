using Microsoft.AspNetCore.Authorization;
using SharedKernel.Authorization;
using System.Security.Claims;

namespace WebApi.Authorization;

/// <summary>
/// Requirement for permission-based authorization
/// </summary>
public sealed class PermissionRequirement : IAuthorizationRequirement
{
    public string Permission { get; }

    public PermissionRequirement(string permission)
    {
        Permission = permission;
    }
}

/// <summary>
/// Handler that checks if the user's role has the required permission
/// </summary>
public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly ILogger<PermissionAuthorizationHandler> _logger;

    public PermissionAuthorizationHandler(ILogger<PermissionAuthorizationHandler> logger)
    {
        _logger = logger;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        // Collect all role claims — a user may hold multiple roles (e.g., Member and Owner)
        var roleClaims = context.User
            .FindAll(ClaimTypes.Role)
            .Select(c => c.Value)
            .Where(r => !string.IsNullOrEmpty(r))
            .ToList();

        if (roleClaims.Count == 0)
        {
            _logger.LogWarning("User {UserId} has no role claims", userId);
            return Task.CompletedTask;
        }

        // Grant access if any of the user's roles carries the required permission
        var grantingRole = roleClaims.FirstOrDefault(role =>
            Roles.RolePermissions.TryGetValue(role, out var perms) &&
            perms.Contains(requirement.Permission));

        if (grantingRole is not null)
        {
            _logger.LogDebug(
                "User {UserId} with role {Role} granted permission {Permission}",
                userId, grantingRole, requirement.Permission);

            context.Succeed(requirement);
        }
        else
        {
            _logger.LogWarning(
                "User {UserId} with roles [{Roles}] denied permission {Permission}",
                userId, string.Join(", ", roleClaims), requirement.Permission);
        }

        return Task.CompletedTask;
    }
}
