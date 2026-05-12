using SharedKernel.Domain.Enums;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.Application.Queries.GetTaskDetails;

/// <summary>
/// Full details of a task.
/// Comments are not embedded — use the dedicated GET /tasks/{id}/comments endpoint for paginated comments.
/// </summary>
public sealed record TaskDetailsDto(
    Guid Id,
    Guid OrganizationId,
    Guid? TeamId,
    string Title,
    string? Description,
    TaskStatusEnum Status,
    TaskPriorityEnum Priority,
    Guid CreatorId,
    string CreatorName,
    Guid? AssigneeId,
    string? AssigneeName,
    DateTime? DueDate,
    DateTime? ReminderAt,
    DateTime? CompletedAt,
    int CommentCount,
    List<TaskLabelDto> Labels,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record TaskLabelDto(
    Guid Id,
    string Name,
    string? Color,
    DateTime CreatedAt);
