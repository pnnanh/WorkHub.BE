using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;

namespace Teams.Application.Queries.GetTeamMembers;

public sealed record GetTeamMembersQuery(
    Guid TeamId,
    int PageNumber = 1,
    int PageSize = 10) : IQuery<Result<PagedList<TeamMemberDto>>>;
