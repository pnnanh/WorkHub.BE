using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace Tasks.Application.Queries.SearchTasks;

public sealed record SearchTasksQuery(
    Guid OrganizationId,
    Guid? TeamId,
    Guid? AssigneeId,
    TaskStatusEnum? Status,
    TaskPriorityEnum? Priority,
    DateTime? DueDateFrom,
    DateTime? DueDateTo,
    string? SearchTerm,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<Result<SearchTasksResponse>>;

public sealed record SearchTasksResponse(
    List<TaskSearchResultDto> Tasks,
    int TotalCount,
    int PageNumber,
    int PageSize
);

public sealed record TaskSearchResultDto(
    Guid Id,
    string Title,
    string? Description,
    TaskStatusEnum Status,
    TaskPriorityEnum Priority,
    Guid? AssigneeId,
    string? AssigneeName,
    Guid? TeamId,
    string? TeamName,
    DateTime? DueDate,
    DateTime CreatedAt
);
