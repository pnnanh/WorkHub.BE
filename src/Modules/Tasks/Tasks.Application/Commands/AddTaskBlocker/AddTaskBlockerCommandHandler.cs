using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Entities;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Commands.AddTaskBlocker;

internal sealed class AddTaskBlockerCommandHandler : ICommandHandler<AddTaskBlockerCommand, Result>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITasksUnitOfWork _unitOfWork;

    public AddTaskBlockerCommandHandler(
        ITaskRepository taskRepository,
        ITasksUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AddTaskBlockerCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdWithBlockersAsync(
            TaskId.From(request.TaskId), cancellationToken);

        if (task is null)
            return Result.Failure(Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));

        var blockerTask = await _taskRepository.GetByIdAsync(
            TaskId.From(request.BlockerTaskId), cancellationToken);

        if (blockerTask is null)
            return Result.Failure(Error.NotFound(ErrorCodes.TaskNotFound, "Blocker task not found"));

        if (task.OrganizationId != blockerTask.OrganizationId)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskDependencyCycle, "Blocker must belong to the same organization"));

        // Load all dependencies in the organization for DAG cycle detection
        var allDependencies = await _taskRepository.GetAllDependenciesAsync(
            task.OrganizationId, cancellationToken);

        var result = task.AddBlocker(request.BlockerTaskId, allDependencies);
        if (result.IsFailure)
            return result;

        await _taskRepository.UpdateAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
