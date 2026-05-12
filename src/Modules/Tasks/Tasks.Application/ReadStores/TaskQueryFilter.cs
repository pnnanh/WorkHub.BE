using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.Application.ReadStores;

public enum TaskSortBy
{
    CreatedAt,
    DueDate,
    Priority,
    Status,
    Title
}

public enum SortOrder
{
    Ascending,
    Descending
}

/// <summary>
/// Filter criteria for querying tasks from the read store
/// </summary>
public sealed record TaskQueryFilter(
    Guid? OrganizationId = null,
    Guid? TeamId = null,
    Guid? AssigneeId = null,
    TaskStatusEnum? Status = null,
    TaskPriorityEnum? Priority = null,
    string? Search = null,
    DateTime? DueDateFrom = null,
    DateTime? DueDateTo = null,
    TaskSortBy SortBy = TaskSortBy.CreatedAt,
    SortOrder SortOrder = SortOrder.Descending,
    int PageNumber = 1,
    int PageSize = 10
);
