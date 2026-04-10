using SharedKernel.Interfaces;
using Teams.Application.Services;

namespace Teams.Infrastructure.Services;

public sealed class TeamMembershipLookupService : ITeamMembershipLookupService
{
    private readonly IOrganizationMembershipIntegrationService _organizationMembershipIntegrationService;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;

    public TeamMembershipLookupService(
        IOrganizationMembershipIntegrationService organizationMembershipIntegrationService,
        IUserIdentityIntegrationService userIdentityIntegrationService)
    {
        _organizationMembershipIntegrationService = organizationMembershipIntegrationService;
        _userIdentityIntegrationService = userIdentityIntegrationService;
    }

    public async Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _userIdentityIntegrationService.ExistsAsync(userId, cancellationToken);
    }

    public async Task<bool> OrganizationExistsAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await _organizationMembershipIntegrationService.OrganizationExistsAsync(organizationId, cancellationToken);
    }

    public async Task<bool> IsUserMemberOfOrganizationAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _organizationMembershipIntegrationService.IsUserMemberOfOrganizationAsync(
            organizationId,
            userId,
            cancellationToken);
    }

    public async Task<bool> IsUserOrgAdminOrOwnerAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _organizationMembershipIntegrationService.IsUserOrgAdminOrOwnerAsync(
            organizationId,
            userId,
            cancellationToken);
    }

    public async Task<string?> GetUserDisplayNameAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userIdentityIntegrationService.GetByIdAsync(userId, cancellationToken);
        if (user is null)
            return null;

        return $"{user.FirstName} {user.LastName}".Trim();
    }
}
