using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Interfaces;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Commands.AddChecklistItem;

internal sealed class AddChecklistItemCommandHandler : ICommandHandler<AddChecklistItemCommand, Result<Guid>>
{
    private readonly ITaskRepository _taskRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AddChecklistItemCommandHandler(
        ITaskRepository taskRepository,
        IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(AddChecklistItemCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
            return Result<Guid>.Failure(Error.NotFound("Task.NotFound", "Task not found"));

        var result = task.AddChecklistItem(request.Description, request.RequestingUserId);
        if (result.IsFailure)
            return Result<Guid>.Failure(result.Error);

        await _taskRepository.UpdateAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Get the added item ID from the task
        var addedItem = task.ChecklistItems.Last();
        return Result<Guid>.Success(addedItem.Id);
    }
}
