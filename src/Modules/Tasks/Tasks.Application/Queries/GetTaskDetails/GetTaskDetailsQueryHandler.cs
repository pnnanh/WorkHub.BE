using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Queries.GetTaskDetails;

internal sealed class GetTaskDetailsQueryHandler
    : IQueryHandler<GetTaskDetailsQuery, Result<TaskDetailsDto>>
{
    private readonly ITaskRepository _taskRepository;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public GetTaskDetailsQueryHandler(
        ITaskRepository taskRepository,
        IUserIdentityIntegrationService userIdentityIntegrationService,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _taskRepository = taskRepository;
        _userIdentityIntegrationService = userIdentityIntegrationService;
        _currentUserService = currentUserService;
        _orgMembershipService = orgMembershipService;
    }

    public async Task<Result<TaskDetailsDto>> Handle(
        GetTaskDetailsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<TaskDetailsDto>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
        {
            return Result<TaskDetailsDto>.Failure(
                Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));
        }

        if (!await _orgMembershipService.IsUserMemberOfOrganizationAsync(task.OrganizationId, currentUserId, cancellationToken))
            return Result<TaskDetailsDto>.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "You do not have access to this task"));

        var creatorTask = _userIdentityIntegrationService.GetByIdAsync(task.CreatorId, cancellationToken);
        var assigneeTask = task.AssigneeId.HasValue
            ? _userIdentityIntegrationService.GetByIdAsync(task.AssigneeId.Value, cancellationToken)
            : System.Threading.Tasks.Task.FromResult<IntegrationUserInfo?>(null);

        await System.Threading.Tasks.Task.WhenAll(creatorTask, assigneeTask);

        var creator = await creatorTask;
        var assignee = await assigneeTask;

        var dto = new TaskDetailsDto(
            task.Id.Value,
            task.OrganizationId,
            task.TeamId,
            task.Title.Value,
            task.Description,
            task.Status,
            task.Priority,
            task.CreatorId,
            FormatDisplayName(creator),
            task.AssigneeId,
            assignee is not null ? FormatDisplayName(assignee) : null,
            task.DueDate,
            task.ReminderAt,
            task.CompletedAt,
            task.Comments.Count,
            task.Labels.Select(l => new TaskLabelDto(l.Id, l.Name, l.Color, l.CreatedAt)).ToList(),
            task.CreatedAt,
            task.UpdatedAt);

        return Result<TaskDetailsDto>.Success(dto);
    }

    private static string FormatDisplayName(IntegrationUserInfo? user)
    {
        if (user is null) return string.Empty;
        var name = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrWhiteSpace(name) ? user.Email : name;
    }
}
