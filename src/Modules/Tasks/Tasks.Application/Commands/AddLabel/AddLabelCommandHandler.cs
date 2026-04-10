using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Commands.AddLabel;

internal sealed class AddLabelCommandHandler : ICommandHandler<AddLabelCommand, Result<Guid>>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITasksUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AddLabelCommandHandler(
        ITaskRepository taskRepository,
        ITasksUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<Guid>> Handle(AddLabelCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
            return Result<Guid>.Failure(Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));

        var result = task.AddLabel(request.Name, request.Color, _dateTimeProvider.UtcNow);
        if (result.IsFailure)
            return Result<Guid>.Failure(result.Error);

        await _taskRepository.UpdateAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var addedLabel = task.Labels.Last();
        return Result<Guid>.Success(addedLabel.Id);
    }
}
