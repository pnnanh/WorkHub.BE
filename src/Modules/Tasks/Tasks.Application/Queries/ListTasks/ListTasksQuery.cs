using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.Application.Queries.ListTasks;

public sealed record ListTasksQuery(
Guid? OrganizationId = null,
Guid? TeamId = null,
Guid? AssigneeId = null,
TaskStatusEnum? Status = null,
TaskPriorityEnum? Priority = null,
int PageNumber = 1,
int PageSize = 10) : IQuery<Result<PagedList<TaskListItemDto>>>;
