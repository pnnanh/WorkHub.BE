using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Teams.Application.ReadStores;

namespace Teams.Application.Queries.GetTeamStatistics;

public sealed class GetTeamStatisticsQueryHandler : IQueryHandler<GetTeamStatisticsQuery, Result<TeamStatisticsDto>>
{
    private readonly ITeamReadStore _readStore;

    public GetTeamStatisticsQueryHandler(ITeamReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<TeamStatisticsDto>> Handle(GetTeamStatisticsQuery request, CancellationToken cancellationToken)
    {
        var statistics = await _readStore.GetTeamStatisticsAsync(request.TeamId, cancellationToken);
        return Result<TeamStatisticsDto>.Success(statistics);
    }
}
