using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Tasks.Application.ReadStores;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.Application.Queries.ListTasks;

public sealed record ListTasksQuery(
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
int PageSize = 10) : IQuery<Result<PagedList<TaskListItemDto>>>;
