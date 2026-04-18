using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Caching;

namespace Auth.Application.Queries.GetPermissions;

public sealed record GetPermissionsQuery(Guid UserId) : IQuery<Result<GetPermissionsDto>>, ICachedQuery
{
    public string CacheKey => CacheKeys.AuthPermissions(UserId);

    // Keep this short because permissions can change frequently through membership updates.
    public TimeSpan TimeToLive => TimeSpan.FromSeconds(45);
}

public sealed record GetPermissionsDto(
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    IReadOnlyDictionary<Guid, string> OrganizationRoles);
