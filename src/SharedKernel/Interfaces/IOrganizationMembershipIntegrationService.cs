namespace SharedKernel.Interfaces;

public interface IOrganizationMembershipIntegrationService
{
    Task<bool> OrganizationExistsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<bool> IsUserMemberOfOrganizationAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<bool> IsUserOrgAdminOrOwnerAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<List<Guid>> GetOrganizationIdsForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<List<Guid>> GetAdminAndOwnerUserIdsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<List<Guid>> GetMemberUserIdsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);

}
