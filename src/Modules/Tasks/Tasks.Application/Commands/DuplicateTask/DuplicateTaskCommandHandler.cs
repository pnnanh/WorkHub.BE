using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Interfaces;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;
using TaskAggregate = Tasks.Domain.Aggregates.Task;

namespace Tasks.Application.Commands.DuplicateTask;

internal sealed class DuplicateTaskCommandHandler : ICommandHandler<DuplicateTaskCommand, Result<Guid>>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public DuplicateTaskCommandHandler(
        ITaskRepository taskRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(DuplicateTaskCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var originalTask = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (originalTask is null)
            return Result<Guid>.Failure(Error.NotFound("Task.NotFound", "Task not found"));

        // Create a duplicate with a modified title
        var duplicateTitle = $"{originalTask.Title} (Copy)";


        var duplicateResult = TaskAggregate.Create(
            originalTask.OrganizationId,
            originalTask.TeamId,
            duplicateTitle,
            originalTask.Description,
            originalTask.Priority,
            currentUserId,
            originalTask.DueDate);

        if (duplicateResult.IsFailure)
            return Result<Guid>.Failure(duplicateResult.Error);

        // Copy checklist items
        foreach (var item in originalTask.ChecklistItems)
        {
            duplicateResult.Value.AddChecklistItem(item.Description, currentUserId);
        }

        await _taskRepository.AddAsync(duplicateResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(duplicateResult.Value.Id.Value);
    }
}


