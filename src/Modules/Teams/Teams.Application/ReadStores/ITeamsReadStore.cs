using BuildingBlocks.Pagination;
using Teams.Application.Queries.GetTeamMembers;
using Teams.Application.Queries.ListTeams;

namespace Teams.Application.ReadStores;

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
}
