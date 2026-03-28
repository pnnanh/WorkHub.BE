using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using Teams.Application.Services;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Teams.Infrastructure.Services;

public sealed class TeamMembershipLookupService : ITeamMembershipLookupService
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IUserRepository _userRepository;

    public TeamMembershipLookupService(
        IOrganizationRepository organizationRepository,
        IUserRepository userRepository)
    {
        _organizationRepository = organizationRepository;
        _userRepository = userRepository;
    }

    public async Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(userId), cancellationToken);
        return user is not null;
    }

    public async Task<bool> OrganizationExistsAsync(Guid organizationId, CancellationToken cancellationToken = default)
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
}
