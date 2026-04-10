using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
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
        var filter = new TaskQueryFilter(
            OrganizationId: request.OrganizationId,
            TeamId: request.TeamId,
            AssigneeId: request.AssigneeId,
            Status: request.Status,
            Priority: request.Priority,
            SortBy: request.SortBy,
            SortOrder: request.SortOrder,
            PageNumber: request.PageNumber,
            PageSize: request.PageSize);

        var tasks = await _readStore.GetTasksAsync(filter, cancellationToken);

        return Result<PagedList<TaskListItemDto>>.Success(tasks);
    }
}
