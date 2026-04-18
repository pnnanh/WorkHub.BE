namespace SharedKernel.Interfaces;

/// <summary>
/// Interface for validating team membership across module boundaries.
/// Implemented by Teams module Infrastructure layer.
/// </summary>
public interface ITeamMembershipIntegrationService
{
    /// <summary>
    /// Checks if a user is a member of a specific team.
    /// </summary>
    /// <param name="teamId">The team identifier</param>
    /// <param name="userId">The user identifier</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if user is a member of the team; otherwise false</returns>
    Task<bool> IsUserMemberOfTeamAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a user is a lead of a specific team.
    /// </summary>
    /// <param name="teamId">The team identifier</param>
    /// <param name="userId">The user identifier</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if user is a lead of the team; otherwise false</returns>
    Task<bool> IsUserTeamLeadAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all team IDs that a user belongs to within an organization.
    /// </summary>
    /// <param name="organizationId">The organization identifier</param>
    /// <param name="userId">The user identifier</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of team IDs</returns>
    Task<List<Guid>> GetUserTeamsInOrganizationAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all user IDs that are currently members of a team.
    /// </summary>
    Task<List<Guid>> GetTeamMemberUserIdsAsync(
        Guid teamId,
        CancellationToken cancellationToken = default);
}
