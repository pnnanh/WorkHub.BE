using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;
using SharedKernel.Errors;
using SharedKernel.Interfaces;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Commands.AssignTask;

internal sealed class AssignTaskCommandHandler : ICommandHandler<AssignTaskCommand, Result>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _organizationMembershipIntegrationService;
    private readonly ITeamMembershipIntegrationService _teamMembershipIntegrationService;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;
    private readonly ITasksUnitOfWork _unitOfWork;

    public AssignTaskCommandHandler(
        ITaskRepository taskRepository,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService organizationMembershipIntegrationService,
        ITeamMembershipIntegrationService teamMembershipIntegrationService,
        IUserIdentityIntegrationService userIdentityIntegrationService,
        ITasksUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _currentUserService = currentUserService;
        _organizationMembershipIntegrationService = organizationMembershipIntegrationService;
        _teamMembershipIntegrationService = teamMembershipIntegrationService;
        _userIdentityIntegrationService = userIdentityIntegrationService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AssignTaskCommand request, CancellationToken cancellationToken)
    {
        // 1. Verify task exists
        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
            return Result.Failure(TaskErrors.NotFound(request.TaskId));

        // 2. Verify current user is authenticated
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        // 3. Verify assignee exists and is active
        var assignee = await _userIdentityIntegrationService.GetByIdAsync(
            request.AssigneeId,
            cancellationToken);

        if (assignee is null || assignee.Status != UserStatus.Active)
            return Result.Failure(TaskErrors.AssigneeInactive(request.AssigneeId));

        // 4. Verify assignee is a member of the task's organization
        var isOrgMember = await _organizationMembershipIntegrationService.IsUserMemberOfOrganizationAsync(
            task.OrganizationId,
            request.AssigneeId,
            cancellationToken);

        if (!isOrgMember)
            return Result.Failure(TaskErrors.AssigneeNotInOrganization(request.AssigneeId, task.OrganizationId));

        // 5. If task is team-scoped, verify assignee is a member of that team
        if (task.TeamId.HasValue)
        {
            var isTeamMember = await _teamMembershipIntegrationService.IsUserMemberOfTeamAsync(
                task.TeamId.Value,
                request.AssigneeId,
                cancellationToken);

            if (!isTeamMember)
                return Result.Failure(TaskErrors.AssigneeNotInTeam(request.AssigneeId, task.TeamId.Value));
        }

        // 6. Perform the assignment and enforce domain invariants
        var assignResult = task.Assign(request.AssigneeId, currentUserId);
        if (assignResult.IsFailure)
            return assignResult;

        // 7. Persist changes
        await _taskRepository.UpdateAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
