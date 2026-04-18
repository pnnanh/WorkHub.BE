namespace Infrastructure.Persistence;

using System.Security;
using Microsoft.AspNetCore.Http;
using SharedKernel.Interfaces;

/// <summary>
/// Runtime fail-safe for organization-scoped reads in authenticated HTTP requests.
/// Throws SecurityException if an org-scoped query executes without org context.
/// This provides defense-in-depth beyond EF query filters.
/// </summary>
public static class OrganizationScopeGuard
{
    /// <summary>
    /// Asserts that an organization context is set for this HTTP request.
    /// Called in handlers that require org scoping.
    /// </summary>
    public static void AssertOrganizationContextIsSet(
        IOrganizationContext orgContext,
        IHttpContextAccessor httpContextAccessor)
    {
        var httpContext = httpContextAccessor?.HttpContext;
        var isAuthenticatedHttpRequest = httpContext?.User?.Identity?.IsAuthenticated == true;

        if (isAuthenticatedHttpRequest && !orgContext.HasOrganizationContext)
        {
            throw new SecurityException(
                "Organization context is required for this authenticated request. " +
                "Org-scoped queries must execute within organization context set by middleware.");
        }
    }

    /// <summary>
    /// Asserts org context for a specific entity type (used in handlers).
    /// </summary>
    public static IQueryable<TEntity> AssertScopedQuery<TEntity>(
        this IQueryable<TEntity> query,
        IOrganizationContext orgContext,
        IHttpContextAccessor httpContextAccessor)
        where TEntity : class, BuildingBlocks.Persistence.IOrganizationScoped
    {
        AssertOrganizationContextIsSet(orgContext, httpContextAccessor);
        return query;
    }
}
