using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.Application.ReadStores;

/// <summary>
/// Filter criteria for querying tasks from the read store
/// </summary>
public sealed record TaskQueryFilter(
    Guid? OrganizationId = null,
    Guid? TeamId = null,
    Guid? AssigneeId = null,
    TaskStatusEnum? Status = null,
    TaskPriorityEnum? Priority = null,
    int PageNumber = 1,
    int PageSize = 10
);
