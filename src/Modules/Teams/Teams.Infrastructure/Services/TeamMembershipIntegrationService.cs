using SharedKernel.Interfaces;
using SharedKernel.Domain.Enums;
using Teams.Domain.Aggregates;
using Teams.Domain.Repositories;

namespace Teams.Infrastructure.Services;

/// <summary>
/// Cross-module integration service for validating team membership.
/// This service is part of the Teams module's Infrastructure layer and is
/// consumed by other modules via the SharedKernel interface.
/// </summary>
public sealed class TeamMembershipIntegrationService : ITeamMembershipIntegrationService
{
    private readonly ITeamRepository _teamRepository;
    private readonly IMembershipCache _membershipCache;

    public TeamMembershipIntegrationService(
        ITeamRepository teamRepository,
        IMembershipCache membershipCache)
    {
        _teamRepository = teamRepository;
        _membershipCache = membershipCache;
    }

    /// <summary>
    /// Checks if a user is a member of a specific team.
    /// </summary>
    public async Task<bool> IsUserMemberOfTeamAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _membershipCache.GetOrSetIsUserMemberOfTeamAsync(
            teamId,
            userId,
            async ct =>
            {
                try
                {
                    var team = await _teamRepository.GetByIdAsync(
                        TeamId.From(teamId),
                        ct);

                    if (team is null)
                        return false;

                    // Aggregate handles member collection; check membership directly
                    return team.Members.Any(m => m.UserId == userId);
                }
                catch
                {
                    // If any error occurs (team not found, repo error, etc.), return false
                    return false;
                }
            },
            cancellationToken);
    }

    /// <summary>
    /// Checks if a user is a lead of a specific team.
    /// </summary>
    public async Task<bool> IsUserTeamLeadAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _membershipCache.GetOrSetIsUserTeamLeadAsync(
            teamId,
            userId,
            async ct =>
            {
                try
                {
                    var team = await _teamRepository.GetByIdAsync(
                        TeamId.From(teamId),
                        ct);

                    if (team is null)
                        return false;

                    // Check if user is a team member with Lead role
                    var member = team.Members.FirstOrDefault(m => m.UserId == userId);
                    return member is not null && member.Role == TeamMemberRole.Lead;
                }
                catch
                {
                    return false;
                }
            },
            cancellationToken);
    }

    /// <summary>
    /// Gets all team IDs that a user belongs to within an organization.
    /// </summary>
    public async Task<List<Guid>> GetUserTeamsInOrganizationAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _membershipCache.GetOrSetUserTeamsInOrganizationAsync(
            organizationId,
            userId,
            async ct =>
            {
                try
                {
                    // Get all teams for the user
                    var teams = await _teamRepository.GetByUserIdAsync(userId, ct);

                    // Filter to only teams in the specified organization
                    var teamsInOrg = teams
                        .Where(t => t.OrganizationId == organizationId)
                        .Select(t => t.Id.Value)
                        .ToList();

                    return teamsInOrg;
                }
                catch
                {
                    return new List<Guid>();
                }
            },
            cancellationToken);
    }

    /// <summary>
    /// Gets all user IDs that are currently members of a team.
    /// </summary>
    public async Task<List<Guid>> GetTeamMemberUserIdsAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        return await _membershipCache.GetOrSetTeamMemberUserIdsAsync(
            teamId,
            async ct =>
            {
                try
                {
                    var team = await _teamRepository.GetByIdAsync(
                        TeamId.From(teamId),
                        ct);

                    if (team is null)
                        return new List<Guid>();

                    return team.Members
                        .Select(m => m.UserId)
                        .Distinct()
                        .ToList();
                }
                catch
                {
                    return new List<Guid>();
                }
            },
            cancellationToken);
    }
}
