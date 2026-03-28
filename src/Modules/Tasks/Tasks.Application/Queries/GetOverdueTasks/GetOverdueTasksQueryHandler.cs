using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Tasks.Application.ReadStores;

namespace Tasks.Application.Queries.GetOverdueTasks;

public sealed class GetOverdueTasksQueryHandler : IQueryHandler<GetOverdueTasksQuery, Result<List<OverdueTaskDto>>>
{
    private readonly ITasksReadStore _readStore;

    public GetOverdueTasksQueryHandler(ITasksReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<List<OverdueTaskDto>>> Handle(GetOverdueTasksQuery request, CancellationToken cancellationToken)
    {
        var overdueTasks = await _readStore.GetOverdueTasksAsync(
            request.OrganizationId,
            request.TeamId,
            request.AssigneeId,
            cancellationToken);

        return Result<List<OverdueTaskDto>>.Success(overdueTasks);
    }
}
