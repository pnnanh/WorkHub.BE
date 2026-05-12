using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Authorization;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;

namespace Organization.Infrastructure.Services;

public sealed class OrganizationMembershipIntegrationService : IOrganizationMembershipIntegrationService
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IMembershipCache _membershipCache;

    public OrganizationMembershipIntegrationService(
        IOrganizationRepository organizationRepository,
        IMembershipCache membershipCache)
    {
        _organizationRepository = organizationRepository;
        _membershipCache = membershipCache;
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
        return await _membershipCache.GetOrSetIsUserMemberOfOrganizationAsync(
            organizationId,
            userId,
            async ct =>
            {
                var organization = await _organizationRepository.GetByIdAsync(OrganizationId.From(organizationId), ct);
                return organization is not null && organization.Members.Any(m => m.UserId == userId);
            },
            cancellationToken);
    }

    public async Task<bool> IsUserOrgAdminOrOwnerAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _membershipCache.GetOrSetIsUserOrgAdminOrOwnerAsync(
            organizationId,
            userId,
            async ct =>
            {
                var organization = await _organizationRepository.GetByIdAsync(OrganizationId.From(organizationId), ct);
                return organization is not null && organization.IsAdminOrOwner(userId);
            },
            cancellationToken);
    }

    public async Task<List<Guid>> GetOrganizationIdsForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _membershipCache.GetOrSetOrganizationIdsForUserAsync(
            userId,
            async ct =>
            {
                var organizations = await _organizationRepository.GetByUserIdAsync(userId, ct);
                return organizations.Select(organization => organization.Id.Value).ToList();
            },
            cancellationToken);
    }

    public async Task<List<Guid>> GetAdminAndOwnerUserIdsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        return await _membershipCache.GetOrSetOrganizationAdminAndOwnerUserIdsAsync(
            organizationId,
            async ct =>
            {
                var organization = await _organizationRepository.GetByIdAsync(OrganizationId.From(organizationId), ct);
                if (organization is null)
                {
                    return new List<Guid>();
                }

                return organization.Members
                    .Where(member => member.Role == OrganizationMemberRole.Admin || member.Role == OrganizationMemberRole.Owner)
                    .Select(member => member.UserId)
                    .Distinct()
                    .ToList();
            },
            cancellationToken);
    }

    public async Task<List<Guid>> GetMemberUserIdsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        return await _membershipCache.GetOrSetOrganizationMemberUserIdsAsync(
            organizationId,
            async ct =>
            {
                var organization = await _organizationRepository.GetByIdAsync(OrganizationId.From(organizationId), ct);
                if (organization is null)
                {
                    return new List<Guid>();
                }

                return organization.Members
                    .Select(member => member.UserId)
                    .Distinct()
                    .ToList();
            },
            cancellationToken);
    }

    public async Task<string?> GetHighestOrgRoleForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var orgIds = await GetOrganizationIdsForUserAsync(userId, cancellationToken);
        if (orgIds.Count == 0)
            return null;

        string highestRole = Roles.Member;

        foreach (var orgId in orgIds)
        {
            var organization = await _organizationRepository.GetByIdAsync(OrganizationId.From(orgId), cancellationToken);
            if (organization is null)
                continue;

            var member = organization.Members.FirstOrDefault(m => m.UserId == userId);
            if (member is null)
                continue;

            if (member.Role == OrganizationMemberRole.Owner)
                return Roles.Owner; // Highest possible — short-circuit

            if (member.Role == OrganizationMemberRole.Admin && highestRole == Roles.Member)
                highestRole = Roles.Admin;
        }

        return highestRole;
    }

}
