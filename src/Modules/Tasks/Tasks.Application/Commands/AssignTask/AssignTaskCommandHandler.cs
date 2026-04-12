using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Commands.AssignTask;

internal sealed class AssignTaskCommandHandler : ICommandHandler<AssignTaskCommand, Result>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _organizationMembershipIntegrationService;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;
    private readonly ITasksUnitOfWork _unitOfWork;

    public AssignTaskCommandHandler(
        ITaskRepository taskRepository,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService organizationMembershipIntegrationService,
        IUserIdentityIntegrationService userIdentityIntegrationService,
        ITasksUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _currentUserService = currentUserService;
        _organizationMembershipIntegrationService = organizationMembershipIntegrationService;
        _userIdentityIntegrationService = userIdentityIntegrationService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AssignTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
            return Result.Failure(Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));

        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var isMember = await _organizationMembershipIntegrationService.IsUserMemberOfOrganizationAsync(
            task.OrganizationId,
            request.AssigneeId,
            cancellationToken);

        if (!isMember)
        {
            return Result.Failure(
                Error.Validation(
                    ErrorCodes.TaskAssigneeNotInTeam,
                    "Assignee must be an active member of the task organization"));
        }

        var assignee = await _userIdentityIntegrationService.GetByIdAsync(
            request.AssigneeId,
            cancellationToken);

        if (assignee is null || assignee.Status != UserStatus.Active)
        {
            return Result.Failure(
                Error.Validation(
                    ErrorCodes.TaskAssigneeNotInTeam,
                    "Assignee must be an active member of the task organization"));
        }

        var assignResult = task.Assign(request.AssigneeId, currentUserId);
        if (assignResult.IsFailure)
            return assignResult;

        await _taskRepository.UpdateAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
