using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Commands.BulkAssignTask;

internal sealed class BulkAssignTaskCommandHandler : ICommandHandler<BulkAssignTaskCommand, Result>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITasksUnitOfWork _unitOfWork;

    public BulkAssignTaskCommandHandler(
        ITaskRepository taskRepository,
        ICurrentUserService currentUserService,
        ITasksUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(BulkAssignTaskCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        if (request.TaskIds.Count == 0)
            return Result.Failure(Error.Validation(ErrorCodes.TaskBulkEmpty, "At least one task ID is required"));

        if (request.TaskIds.Count > 100)
            return Result.Failure(Error.Validation(ErrorCodes.TaskBulkMaxItems, "Cannot assign more than 100 tasks at once"));

        var taskIds = request.TaskIds.Distinct().Select(TaskId.From).ToList();
        var tasks = await _taskRepository.GetByIdsAsync(taskIds, cancellationToken);

        if (tasks.Count != taskIds.Count)
            return Result.Failure(Error.NotFound(ErrorCodes.TaskBulkPartialNotFound, "One or more tasks were not found"));

        foreach (var task in tasks)
        {
            var assignResult = task.Assign(request.AssigneeId, currentUserId);
            if (assignResult.IsFailure)
                return assignResult;

            await _taskRepository.UpdateAsync(task, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
