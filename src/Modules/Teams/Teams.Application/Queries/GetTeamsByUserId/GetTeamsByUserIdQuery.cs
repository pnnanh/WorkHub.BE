using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Teams.Application.Queries.ListTeams;

namespace Teams.Application.Queries.GetTeamsByUserId;

public sealed record GetTeamsByUserIdQuery(
    Guid UserId,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<Result<PagedList<TeamListItemDto>>>;
