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
        // Get user's role from claims
        var roleClaim = context.User.FindFirst(ClaimTypes.Role)?.Value;

        if (string.IsNullOrEmpty(roleClaim))
        {
            _logger.LogWarning("User {UserId} has no role claim", 
                context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            return Task.CompletedTask;
        }

        // Check if the role has the required permission
        if (Roles.RolePermissions.TryGetValue(roleClaim, out var permissions) &&
            permissions.Contains(requirement.Permission))
        {
            _logger.LogDebug("User {UserId} with role {Role} granted permission {Permission}",
                context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                roleClaim,
                requirement.Permission);

            context.Succeed(requirement);
        }
        else
        {
            _logger.LogWarning("User {UserId} with role {Role} denied permission {Permission}",
                context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                roleClaim,
                requirement.Permission);
        }

        return Task.CompletedTask;
    }
}
