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

    public GetTaskDetailsQueryHandler(
        ITaskRepository taskRepository,
        IUserIdentityIntegrationService userIdentityIntegrationService)
    {
        _taskRepository = taskRepository;
        _userIdentityIntegrationService = userIdentityIntegrationService;
    }

    public async Task<Result<TaskDetailsDto>> Handle(
        GetTaskDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
        {
            return Result<TaskDetailsDto>.Failure(
                Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));
        }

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
