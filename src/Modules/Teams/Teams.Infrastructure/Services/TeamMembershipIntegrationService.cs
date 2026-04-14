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

    public TeamMembershipIntegrationService(ITeamRepository teamRepository)
    {
        _teamRepository = teamRepository;
    }

    /// <summary>
    /// Checks if a user is a member of a specific team.
    /// </summary>
    public async Task<bool> IsUserMemberOfTeamAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var team = await _teamRepository.GetByIdAsync(
                TeamId.From(teamId),
                cancellationToken);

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
    }

    /// <summary>
    /// Checks if a user is a lead of a specific team.
    /// </summary>
    public async Task<bool> IsUserTeamLeadAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var team = await _teamRepository.GetByIdAsync(
                TeamId.From(teamId),
                cancellationToken);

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
    }

    /// <summary>
    /// Gets all team IDs that a user belongs to within an organization.
    /// </summary>
    public async Task<List<Guid>> GetUserTeamsInOrganizationAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Get all teams for the user
            var teams = await _teamRepository.GetByUserIdAsync(userId, cancellationToken);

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
    }
}
