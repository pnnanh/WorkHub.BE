using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Tasks.Application.ReadStores;

namespace Tasks.Application.Queries.GetTaskComments;

internal sealed class GetTaskCommentsQueryHandler
    : IQueryHandler<GetTaskCommentsQuery, Result<PagedList<TaskCommentDto>>>
{
    private readonly ITasksReadStore _readStore;

    public GetTaskCommentsQueryHandler(ITasksReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<PagedList<TaskCommentDto>>> Handle(
        GetTaskCommentsQuery request,
        CancellationToken cancellationToken)
    {
        var comments = await _readStore.GetCommentsAsync(
            request.TaskId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return Result<PagedList<TaskCommentDto>>.Success(comments);
    }
}
