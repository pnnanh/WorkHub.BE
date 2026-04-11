using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Commands.BulkUpdateTaskStatus;

internal sealed class BulkUpdateTaskStatusCommandHandler : ICommandHandler<BulkUpdateTaskStatusCommand, Result>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITasksUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public BulkUpdateTaskStatusCommandHandler(
        ITaskRepository taskRepository,
        ICurrentUserService currentUserService,
        ITasksUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _taskRepository = taskRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result> Handle(BulkUpdateTaskStatusCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        if (request.TaskIds.Count == 0)
            return Result.Failure(Error.Validation(ErrorCodes.TaskBulkEmpty, "At least one task ID is required"));

        if (request.TaskIds.Count > 100)
            return Result.Failure(Error.Validation(ErrorCodes.TaskBulkMaxItems, "Cannot update more than 100 tasks at once"));

        var taskIds = request.TaskIds.Distinct().Select(TaskId.From).ToList();
        var tasks = await _taskRepository.GetByIdsAsync(taskIds, cancellationToken);

        if (tasks.Count != taskIds.Count)
            return Result.Failure(Error.NotFound(ErrorCodes.TaskBulkPartialNotFound, "One or more tasks were not found"));

        // Only allow status updates for tasks the user owns or is assigned to.
        var unauthorizedTask = tasks.FirstOrDefault(t => t.CreatorId != currentUserId && t.AssigneeId != currentUserId);
        if (unauthorizedTask is not null)
        {
            return Result.Failure(
                Error.Forbidden(
                    ErrorCodes.OrganizationNotAuthorized,
                    "User is not authorized to update one or more tasks"));
        }

        var utcNow = _dateTimeProvider.UtcNow;

        foreach (var task in tasks)
        {
            var statusResult = task.ChangeStatus(request.NewStatus, currentUserId, utcNow);
            if (statusResult.IsFailure)
                return statusResult;

            await _taskRepository.UpdateAsync(task, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
