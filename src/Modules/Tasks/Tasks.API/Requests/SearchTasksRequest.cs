using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.API.Requests;

public sealed record SearchTasksRequest(
    Guid OrganizationId,
    Guid? TeamId = null,
    Guid? AssigneeId = null,
    TaskStatusEnum? Status = null,
    TaskPriorityEnum? Priority = null,
    DateTime? DueDateFrom = null,
    DateTime? DueDateTo = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20
);
