using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Tasks.Application.ReadStores;

namespace Tasks.Application.Queries.GetTaskStatistics;

public sealed class GetTaskStatisticsQueryHandler : IQueryHandler<GetTaskStatisticsQuery, Result<TaskStatisticsDto>>
{
    private readonly ITaskReadStore _readStore;

    public GetTaskStatisticsQueryHandler(ITaskReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<TaskStatisticsDto>> Handle(GetTaskStatisticsQuery request, CancellationToken cancellationToken)
    {
        var statistics = await _readStore.GetTaskStatisticsAsync(
            request.OrganizationId,
            request.TeamId,
            cancellationToken);

        return Result<TaskStatisticsDto>.Success(statistics);
    }
}
