using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Teams.Application.Queries.ListTeams;
using Teams.Application.ReadStores;

namespace Teams.Application.Queries.GetTeamsByUserId;

internal sealed class GetTeamsByUserIdQueryHandler
    : IQueryHandler<GetTeamsByUserIdQuery, Result<PagedList<TeamListItemDto>>>
{
    private readonly ITeamsReadStore _readStore;

    public GetTeamsByUserIdQueryHandler(ITeamsReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<PagedList<TeamListItemDto>>> Handle(
        GetTeamsByUserIdQuery request,
        CancellationToken cancellationToken)
    {
        var teams = await _readStore.GetUserTeamsAsync(
            request.UserId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return Result<PagedList<TeamListItemDto>>.Success(teams);
    }
}
