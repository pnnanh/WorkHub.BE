using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Commands.ToggleChecklistItem;

internal sealed class ToggleChecklistItemCommandHandler : ICommandHandler<ToggleChecklistItemCommand, Result>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITasksUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public ToggleChecklistItemCommandHandler(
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

    public async Task<Result> Handle(ToggleChecklistItemCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
            return Result.Failure(Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));

        var result = task.ToggleChecklistItem(request.ChecklistItemId, request.RequestingUserId, _dateTimeProvider.UtcNow);
        if (result.IsFailure)
            return result;

        await _taskRepository.UpdateAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
