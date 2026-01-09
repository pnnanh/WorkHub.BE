using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Result;
using Tasks.Application.ReadStores;

namespace Tasks.Application.Queries.ListTasks;

internal sealed class ListTasksQueryHandler
    : IQueryHandler<ListTasksQuery, Result<PagedList<TaskListItemDto>>>
{
    private readonly ITasksReadStore _readStore;

    public ListTasksQueryHandler(ITasksReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<PagedList<TaskListItemDto>>> Handle(
        ListTasksQuery request,
        CancellationToken cancellationToken)
    {
        var tasks = await _readStore.GetTasksAsync(
            request.OrganizationId,
            request.TeamId,
            request.Status,
            request.Priority,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return Result<PagedList<TaskListItemDto>>.Success(tasks);
    }
}
