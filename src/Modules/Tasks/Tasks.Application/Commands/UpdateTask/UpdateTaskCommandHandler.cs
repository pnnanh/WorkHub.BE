using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Commands.UpdateTask;

internal sealed class UpdateTaskCommandHandler : ICommandHandler<UpdateTaskCommand, Result>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _organizationMembershipService;
    private readonly ITasksUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UpdateTaskCommandHandler(
        ITaskRepository taskRepository,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService organizationMembershipService,
        ITasksUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _taskRepository = taskRepository;
        _currentUserService = currentUserService;
        _organizationMembershipService = organizationMembershipService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result> Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
            return Result.Failure(Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));

        var isMember = await _organizationMembershipService.IsUserMemberOfOrganizationAsync(
            task.OrganizationId, currentUserId, cancellationToken);
        if (!isMember)
            return Result.Failure(Error.Forbidden(ErrorCodes.OrganizationNotAuthorized, "User is not a member of this organization"));

        var updateResult = task.Update(
            request.Title,
            request.Description,
            request.Priority,
            request.DueDate,
            _dateTimeProvider.UtcNow);

        if (updateResult.IsFailure)
            return updateResult;

        await _taskRepository.UpdateAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
