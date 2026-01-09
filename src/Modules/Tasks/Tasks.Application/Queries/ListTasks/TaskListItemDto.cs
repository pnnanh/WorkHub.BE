using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.Application.Queries.ListTasks;

public sealed record TaskListItemDto(
    Guid Id,
    Guid OrganizationId,
    Guid? TeamId,
    string Title,
    TaskStatusEnum Status,
    TaskPriorityEnum Priority,
    Guid? AssigneeId,
    string? AssigneeName,
    DateTime? DueDate,
    DateTime CreatedAt);
