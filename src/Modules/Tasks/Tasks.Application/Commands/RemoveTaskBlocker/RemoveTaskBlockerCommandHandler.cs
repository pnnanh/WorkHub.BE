using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Commands.RemoveTaskBlocker;

internal sealed class RemoveTaskBlockerCommandHandler : ICommandHandler<RemoveTaskBlockerCommand, Result>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITasksUnitOfWork _unitOfWork;

    public RemoveTaskBlockerCommandHandler(
        ITaskRepository taskRepository,
        ITasksUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(RemoveTaskBlockerCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdWithBlockersAsync(
            TaskId.From(request.TaskId), cancellationToken);

        if (task is null)
            return Result.Failure(Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));

        var result = task.RemoveBlocker(request.BlockerTaskId);
        if (result.IsFailure)
            return result;

        await _taskRepository.UpdateAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
