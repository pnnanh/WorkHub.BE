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

}
