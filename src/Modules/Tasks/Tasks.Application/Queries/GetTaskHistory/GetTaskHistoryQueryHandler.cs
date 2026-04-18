using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Tasks.Application.ReadStores;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Queries.GetTaskHistory;

internal sealed class GetTaskHistoryQueryHandler 
    : IQueryHandler<GetTaskHistoryQuery, Result<List<TaskHistoryDto>>>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITasksReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public GetTaskHistoryQueryHandler(
        ITaskRepository taskRepository,
        ITasksReadStore readStore,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _taskRepository = taskRepository;
        _readStore = readStore;
        _currentUserService = currentUserService;
        _orgMembershipService = orgMembershipService;
    }

    public async Task<Result<List<TaskHistoryDto>>> Handle(
        GetTaskHistoryQuery request, 
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<TaskHistoryDto>>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
            return Result<List<TaskHistoryDto>>.Failure(
                Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));

        if (!await _orgMembershipService.IsUserMemberOfOrganizationAsync(task.OrganizationId, currentUserId, cancellationToken))
            return Result<List<TaskHistoryDto>>.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "You do not have access to this task"));

        var history = await _readStore.GetHistoryAsync(request.TaskId, cancellationToken);
        return Result<List<TaskHistoryDto>>.Success(history);
    }
}
