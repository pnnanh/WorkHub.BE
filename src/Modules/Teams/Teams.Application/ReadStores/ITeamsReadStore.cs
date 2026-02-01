using BuildingBlocks.Pagination;
using Teams.Application.Queries.GetTeamMembers;
using Teams.Application.Queries.GetTeamStatistics;
using Teams.Application.Queries.ListTeams;

namespace Teams.Application.ReadStores;

/// <summary>
/// Read store for team-related queries (consolidated interface)
/// </summary>
public interface ITeamsReadStore
{
    Task<PagedList<TeamListItemDto>> GetTeamsAsync(
        Guid? organizationId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedList<TeamListItemDto>> GetUserTeamsAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedList<TeamMemberDto>> GetMembersAsync(
        Guid teamId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TeamStatisticsDto> GetTeamStatisticsAsync(
        Guid teamId,
        CancellationToken cancellationToken);
}
