using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Domain.Enums;
using Tasks.Domain.Repositories;
using SharedKernel.Interfaces;
using TaskAggregate = Tasks.Domain.Aggregates.Task;

namespace Tasks.Application.Commands.CreateTask;

internal sealed class CreateTaskCommandHandler : ICommandHandler<CreateTaskCommand, Result<Guid>>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITasksUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CreateTaskCommandHandler(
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

    public async Task<Result<Guid>> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
    {
        // Check for duplicate title in organization
        var exists = await _taskRepository.ExistsByTitleAsync(request.OrganizationId, request.Title, cancellationToken);
        if (exists)
        {
            return Result<Guid>.Failure(
                Error.Validation(ErrorCodes.TaskTitleAlreadyExists, "A task with this title already exists in the organization"));
        }

        if (_currentUserService.UserId is not { } currentUserId)
            return Result<Guid>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var taskResult = TaskAggregate.Create(
            request.OrganizationId,
            request.TeamId,
            request.Title,
            request.Description,
            request.Priority,
            currentUserId,
            request.DueDate,
            _dateTimeProvider.UtcNow);

        if (taskResult.IsFailure)
            return Result<Guid>.Failure(taskResult.Error);

        await _taskRepository.AddAsync(taskResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(taskResult.Value.Id.Value);
    }
}
