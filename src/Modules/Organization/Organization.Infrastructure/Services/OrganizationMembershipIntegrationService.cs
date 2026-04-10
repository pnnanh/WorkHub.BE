using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Organization.Infrastructure.Services;

public sealed class OrganizationMembershipIntegrationService : IOrganizationMembershipIntegrationService
{
    private readonly IOrganizationRepository _organizationRepository;

    public OrganizationMembershipIntegrationService(IOrganizationRepository organizationRepository)
    {
        _organizationRepository = organizationRepository;
    }

    public async Task<bool> OrganizationExistsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var organization = await _organizationRepository.GetByIdAsync(OrganizationId.From(organizationId), cancellationToken);
        return organization is not null;
    }

    public async Task<bool> IsUserMemberOfOrganizationAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var organization = await _organizationRepository.GetByIdAsync(OrganizationId.From(organizationId), cancellationToken);
        return organization is not null && organization.Members.Any(m => m.UserId == userId);
    }

    public async Task<bool> IsUserOrgAdminOrOwnerAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var organization = await _organizationRepository.GetByIdAsync(OrganizationId.From(organizationId), cancellationToken);
        return organization is not null && organization.IsAdminOrOwner(userId);
    }

}
