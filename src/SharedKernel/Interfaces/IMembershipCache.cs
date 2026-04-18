namespace SharedKernel.Interfaces;

public interface IMembershipCache
{
    Task<bool> GetOrSetIsUserMemberOfOrganizationAsync(
        Guid organizationId,
        Guid userId,
        Func<CancellationToken, Task<bool>> factory,
        CancellationToken cancellationToken = default);

    Task<bool> GetOrSetIsUserOrgAdminOrOwnerAsync(
        Guid organizationId,
        Guid userId,
        Func<CancellationToken, Task<bool>> factory,
        CancellationToken cancellationToken = default);

    Task<List<Guid>> GetOrSetOrganizationIdsForUserAsync(
        Guid userId,
        Func<CancellationToken, Task<List<Guid>>> factory,
        CancellationToken cancellationToken = default);

    Task<List<Guid>> GetOrSetOrganizationMemberUserIdsAsync(
        Guid organizationId,
        Func<CancellationToken, Task<List<Guid>>> factory,
        CancellationToken cancellationToken = default);

    Task<List<Guid>> GetOrSetOrganizationAdminAndOwnerUserIdsAsync(
        Guid organizationId,
        Func<CancellationToken, Task<List<Guid>>> factory,
        CancellationToken cancellationToken = default);

    Task<bool> GetOrSetIsUserMemberOfTeamAsync(
        Guid teamId,
        Guid userId,
        Func<CancellationToken, Task<bool>> factory,
        CancellationToken cancellationToken = default);

    Task<bool> GetOrSetIsUserTeamLeadAsync(
        Guid teamId,
        Guid userId,
        Func<CancellationToken, Task<bool>> factory,
        CancellationToken cancellationToken = default);

    Task<List<Guid>> GetOrSetUserTeamsInOrganizationAsync(
        Guid organizationId,
        Guid userId,
        Func<CancellationToken, Task<List<Guid>>> factory,
        CancellationToken cancellationToken = default);

    Task<List<Guid>> GetOrSetTeamMemberUserIdsAsync(
        Guid teamId,
        Func<CancellationToken, Task<List<Guid>>> factory,
        CancellationToken cancellationToken = default);

    Task InvalidateForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    Task InvalidateForOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task InvalidateForTeamAsync(Guid teamId, CancellationToken cancellationToken = default);
}
