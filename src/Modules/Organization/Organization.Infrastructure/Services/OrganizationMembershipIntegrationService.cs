using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Domain.Enums;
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

    public async Task<List<Guid>> GetOrganizationIdsForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var organizations = await _organizationRepository.GetByUserIdAsync(userId, cancellationToken);
        return organizations.Select(organization => organization.Id.Value).ToList();
    }

    public async Task<List<Guid>> GetAdminAndOwnerUserIdsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var organization = await _organizationRepository.GetByIdAsync(OrganizationId.From(organizationId), cancellationToken);
        if (organization is null)
        {
            return new List<Guid>();
        }

        return organization.Members
            .Where(member => member.Role == OrganizationMemberRole.Admin || member.Role == OrganizationMemberRole.Owner)
            .Select(member => member.UserId)
            .Distinct()
            .ToList();
    }

}
