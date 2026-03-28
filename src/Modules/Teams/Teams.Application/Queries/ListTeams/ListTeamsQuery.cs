using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;

namespace Teams.Application.Queries.ListTeams;

public sealed record ListTeamsQuery(
    Guid? OrganizationId = null,
    int PageNumber = 1,
    int PageSize = 10) : IQuery<Result<PagedList<TeamListItemDto>>>;
