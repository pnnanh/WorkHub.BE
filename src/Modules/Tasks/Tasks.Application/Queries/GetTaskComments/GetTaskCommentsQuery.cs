using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;

namespace Tasks.Application.Queries.GetTaskComments;

public sealed record GetTaskCommentsQuery(
    Guid TaskId,
    int PageNumber = 1,
    int PageSize = 10) : IQuery<Result<PagedList<TaskCommentDto>>>;
