using Infrastructure.Caching;
using SharedKernel.Interfaces;

namespace Infrastructure.Services;

public sealed class MembershipCache : IMembershipCache
{
    private static readonly TimeSpan MembershipTtl = TimeSpan.FromSeconds(45);

    private readonly ICacheService _cache;

    public MembershipCache(ICacheService cache)
    {
        _cache = cache;
    }

    public Task<bool> GetOrSetIsUserMemberOfOrganizationAsync(
        Guid organizationId,
        Guid userId,
        Func<CancellationToken, Task<bool>> factory,
        CancellationToken cancellationToken = default)
    {
        return _cache.GetOrSetAsync(OrgUserMemberKey(organizationId, userId), factory, MembershipTtl, cancellationToken);
    }

    public Task<bool> GetOrSetIsUserOrgAdminOrOwnerAsync(
        Guid organizationId,
        Guid userId,
        Func<CancellationToken, Task<bool>> factory,
        CancellationToken cancellationToken = default)
    {
        return _cache.GetOrSetAsync(OrgUserAdminOwnerKey(organizationId, userId), factory, MembershipTtl, cancellationToken);
    }

    public Task<List<Guid>> GetOrSetOrganizationIdsForUserAsync(
        Guid userId,
        Func<CancellationToken, Task<List<Guid>>> factory,
        CancellationToken cancellationToken = default)
    {
        return GetOrEmptyAsync(UserOrganizationIdsKey(userId), factory, cancellationToken);
    }

    public Task<List<Guid>> GetOrSetOrganizationMemberUserIdsAsync(
        Guid organizationId,
        Func<CancellationToken, Task<List<Guid>>> factory,
        CancellationToken cancellationToken = default)
    {
        return GetOrEmptyAsync(OrganizationMemberIdsKey(organizationId), factory, cancellationToken);
    }

    public Task<List<Guid>> GetOrSetOrganizationAdminAndOwnerUserIdsAsync(
        Guid organizationId,
        Func<CancellationToken, Task<List<Guid>>> factory,
        CancellationToken cancellationToken = default)
    {
        return GetOrEmptyAsync(OrganizationAdminOwnerIdsKey(organizationId), factory, cancellationToken);
    }

    public Task<bool> GetOrSetIsUserMemberOfTeamAsync(
        Guid teamId,
        Guid userId,
        Func<CancellationToken, Task<bool>> factory,
        CancellationToken cancellationToken = default)
    {
        return _cache.GetOrSetAsync(TeamUserMemberKey(teamId, userId), factory, MembershipTtl, cancellationToken);
    }

    public Task<bool> GetOrSetIsUserTeamLeadAsync(
        Guid teamId,
        Guid userId,
        Func<CancellationToken, Task<bool>> factory,
        CancellationToken cancellationToken = default)
    {
        return _cache.GetOrSetAsync(TeamUserLeadKey(teamId, userId), factory, MembershipTtl, cancellationToken);
    }

    public Task<List<Guid>> GetOrSetUserTeamsInOrganizationAsync(
        Guid organizationId,
        Guid userId,
        Func<CancellationToken, Task<List<Guid>>> factory,
        CancellationToken cancellationToken = default)
    {
        return GetOrEmptyAsync(UserTeamsInOrganizationKey(organizationId, userId), factory, cancellationToken);
    }

    public Task<List<Guid>> GetOrSetTeamMemberUserIdsAsync(
        Guid teamId,
        Func<CancellationToken, Task<List<Guid>>> factory,
        CancellationToken cancellationToken = default)
    {
        return GetOrEmptyAsync(TeamMemberUserIdsKey(teamId), factory, cancellationToken);
    }

    public Task InvalidateForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return _cache.RemoveByPrefixAsync($"membership:user:{userId}", cancellationToken);
    }

    public Task InvalidateForOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return _cache.RemoveByPrefixAsync($"membership:org:{organizationId}", cancellationToken);
    }

    public Task InvalidateForTeamAsync(Guid teamId, CancellationToken cancellationToken = default)
    {
        return _cache.RemoveByPrefixAsync($"membership:team:{teamId}", cancellationToken);
    }

    private static string OrgUserMemberKey(Guid organizationId, Guid userId)
        => $"membership:org:{organizationId}:member:{userId}";

    private static string OrgUserAdminOwnerKey(Guid organizationId, Guid userId)
        => $"membership:org:{organizationId}:admin-owner:{userId}";

    private static string UserOrganizationIdsKey(Guid userId)
        => $"membership:user:{userId}:org-ids";

    private static string OrganizationMemberIdsKey(Guid organizationId)
        => $"membership:org:{organizationId}:member-user-ids";

    private static string OrganizationAdminOwnerIdsKey(Guid organizationId)
        => $"membership:org:{organizationId}:admin-owner-user-ids";

    private static string TeamUserMemberKey(Guid teamId, Guid userId)
        => $"membership:team:{teamId}:member:{userId}";

    private static string TeamUserLeadKey(Guid teamId, Guid userId)
        => $"membership:team:{teamId}:lead:{userId}";

    private static string UserTeamsInOrganizationKey(Guid organizationId, Guid userId)
        => $"membership:user:{userId}:org:{organizationId}:team-ids";

    private static string TeamMemberUserIdsKey(Guid teamId)
        => $"membership:team:{teamId}:member-user-ids";

    private async Task<List<Guid>> GetOrEmptyAsync(
        string key,
        Func<CancellationToken, Task<List<Guid>>> factory,
        CancellationToken cancellationToken)
    {
        return await _cache.GetOrSetAsync(key, factory, MembershipTtl, cancellationToken)
            ?? new List<Guid>();
    }
}
