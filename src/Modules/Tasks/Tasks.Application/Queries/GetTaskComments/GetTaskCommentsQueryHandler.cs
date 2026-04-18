using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Tasks.Application.ReadStores;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Queries.GetTaskComments;

internal sealed class GetTaskCommentsQueryHandler
    : IQueryHandler<GetTaskCommentsQuery, Result<PagedList<TaskCommentDto>>>
{
    private readonly ITasksReadStore _readStore;
    private readonly ITaskRepository _taskRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public GetTaskCommentsQueryHandler(
        ITasksReadStore readStore,
        ITaskRepository taskRepository,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _readStore = readStore;
        _taskRepository = taskRepository;
        _currentUserService = currentUserService;
        _orgMembershipService = orgMembershipService;
    }

    public async Task<Result<PagedList<TaskCommentDto>>> Handle(
        GetTaskCommentsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<PagedList<TaskCommentDto>>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        var task = await _taskRepository.GetByIdAsync(TaskId.From(request.TaskId), cancellationToken);
        if (task is null)
            return Result<PagedList<TaskCommentDto>>.Failure(
                Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));

        if (!await _orgMembershipService.IsUserMemberOfOrganizationAsync(task.OrganizationId, currentUserId, cancellationToken))
            return Result<PagedList<TaskCommentDto>>.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "You do not have access to this task"));

        var comments = await _readStore.GetCommentsAsync(
            request.TaskId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return Result<PagedList<TaskCommentDto>>.Success(comments);
    }
}
