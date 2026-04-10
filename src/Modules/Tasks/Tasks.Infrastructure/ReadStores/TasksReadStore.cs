using BuildingBlocks.Pagination;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;
using Tasks.Application.Queries.GetTaskComments;
using Tasks.Application.Queries.GetTaskHistory;
using Tasks.Application.Queries.ListTasks;
using Tasks.Application.Queries.SearchTasks;
using Tasks.Application.ReadStores;
using Tasks.Infrastructure.EF;

namespace Tasks.Infrastructure.ReadStores;

/// <summary>
/// Consolidated read store implementation for all task queries
/// </summary>
public sealed class TasksReadStore : ITasksReadStore
{
    private readonly TasksDbContext _context;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;

    public TasksReadStore(
        TasksDbContext context,
        IUserIdentityIntegrationService userIdentityIntegrationService)
    {
        _context = context;
        _userIdentityIntegrationService = userIdentityIntegrationService;
    }

    public async System.Threading.Tasks.Task<PagedList<TaskListItemDto>> GetTasksAsync(
        TaskQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Tasks
            .AsNoTracking() // ? Read-only optimization
            .AsQueryable();

        if (filter.OrganizationId.HasValue)
        {
            query = query.Where(t => t.OrganizationId == filter.OrganizationId.Value);
        }

        if (filter.TeamId.HasValue)
        {
            query = query.Where(t => t.TeamId == filter.TeamId.Value);
        }

        if (filter.AssigneeId.HasValue)
        {
            query = query.Where(t => t.AssigneeId == filter.AssigneeId.Value);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(t => t.Status == filter.Status.Value);
        }

        if (filter.Priority.HasValue)
        {
            query = query.Where(t => t.Priority == filter.Priority.Value);
        }

        // Apply sorting
        IOrderedQueryable<Domain.Aggregates.Task> orderedQuery = (filter.SortBy, filter.SortOrder) switch
        {
            (TaskSortBy.DueDate, SortOrder.Ascending) => query.OrderBy(t => t.DueDate),
            (TaskSortBy.DueDate, SortOrder.Descending) => query.OrderByDescending(t => t.DueDate),
            (TaskSortBy.Priority, SortOrder.Ascending) => query.OrderBy(t => t.Priority),
            (TaskSortBy.Priority, SortOrder.Descending) => query.OrderByDescending(t => t.Priority),
            (TaskSortBy.Status, SortOrder.Ascending) => query.OrderBy(t => t.Status),
            (TaskSortBy.Status, SortOrder.Descending) => query.OrderByDescending(t => t.Status),
            (TaskSortBy.Title, SortOrder.Ascending) => query.OrderBy(t => t.Title.Value),
            (TaskSortBy.Title, SortOrder.Descending) => query.OrderByDescending(t => t.Title.Value),
            (_, SortOrder.Ascending) => query.OrderBy(t => t.CreatedAt),
            _ => query.OrderByDescending(t => t.CreatedAt),
        };

        // Use projection instead of Include to avoid N+1
        var result = orderedQuery
            .Select(t => new TaskListItemDto(
                t.Id.Value,
                t.OrganizationId,
                t.TeamId,
                t.Title.Value,
                t.Status,
                t.Priority,
                t.AssigneeId,
                "", // AssigneeName - will be filled by UserLookupCache
                t.DueDate,
                t.CreatedAt));

        return await result.ToPagedListAsync(filter.PageNumber, filter.PageSize, cancellationToken);
    }

    public async System.Threading.Tasks.Task<PagedList<TaskListItemDto>> GetUserTasksAsync(
        Guid userId,
        TaskStatusEnum? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Tasks
            .AsNoTracking() // ? Read-only optimization
            .Where(t => t.AssigneeId == userId || t.CreatorId == userId);

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);

        }

        // ? Use projection - no Include needed
        var result = query
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TaskListItemDto(
                t.Id.Value,
                t.OrganizationId,
                t.TeamId,
                t.Title.Value,
                t.Status,
                t.Priority,
                t.AssigneeId,
                "", // AssigneeName - will be filled by UserLookupCache
                t.DueDate,
                t.CreatedAt));

        return await result.ToPagedListAsync(pageNumber, pageSize, cancellationToken);
    }

    public async System.Threading.Tasks.Task<PagedList<TaskCommentDto>> GetCommentsAsync(
        Guid taskId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var pagedComments = await _context.TaskComments
            .Where(c => Microsoft.EntityFrameworkCore.EF.Property<Guid>(c, "TaskId_FK") == taskId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new { c.Id, c.UserId, c.Content, c.CreatedAt })
            .ToPagedListAsync(pageNumber, pageSize, cancellationToken);

        var distinctUserIds = pagedComments.Items.Select(c => c.UserId).Distinct().ToList();
        var userLookupTasks = distinctUserIds.ToDictionary(
            id => id,
            id => _userIdentityIntegrationService.GetByIdAsync(id, cancellationToken));
        await System.Threading.Tasks.Task.WhenAll(userLookupTasks.Values);
        var usersById = userLookupTasks.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.Result);

        var mappedItems = pagedComments.Items
            .Select(c =>
            {
                usersById.TryGetValue(c.UserId, out var user);
                return new TaskCommentDto(
                    c.Id,
                    c.UserId,
                    FormatDisplayName(user),
                    c.Content,
                    c.CreatedAt);
            })
            .ToList();

        return PagedList<TaskCommentDto>.Create(
            mappedItems,
            pagedComments.PageNumber,
            pagedComments.PageSize,
            pagedComments.TotalCount);
    }

    private static string FormatDisplayName(IntegrationUserInfo? user)
    {
        if (user is null) return string.Empty;
        var name = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrWhiteSpace(name) ? user.Email : name;
    }

    public System.Threading.Tasks.Task<List<TaskHistoryDto>> GetHistoryAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return GetHistoryInternalAsync(taskId, cancellationToken);
    }

    private async System.Threading.Tasks.Task<List<TaskHistoryDto>> GetHistoryInternalAsync(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var task = await _context.Tasks
            .AsNoTracking()
            .Where(t => Microsoft.EntityFrameworkCore.EF.Property<Guid>(t, "Id_Guid") == taskId)
            .Select(t => new
            {
                t.CreatorId,
                t.CreatedAt,
                t.UpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (task is null)
            return [];

        var history = new List<TaskHistoryDto>
        {
            new(
                Id: Guid.NewGuid(),
                TaskId: taskId,
                UserId: task.CreatorId,
                UserName: null,
                Action: "TaskCreated",
                OldValue: null,
                NewValue: null,
                ChangedAt: task.CreatedAt)
        };

        if (task.UpdatedAt.HasValue && task.UpdatedAt.Value > task.CreatedAt)
        {
            history.Add(new TaskHistoryDto(
                Id: Guid.NewGuid(),
                TaskId: taskId,
                UserId: task.CreatorId,
                UserName: null,
                Action: "TaskUpdated",
                OldValue: null,
                NewValue: null,
                ChangedAt: task.UpdatedAt.Value));
        }

        var comments = await _context.TaskComments
            .AsNoTracking()
            .Where(c => Microsoft.EntityFrameworkCore.EF.Property<Guid>(c, "TaskId_FK") == taskId)
            .Select(c => new
            {
                c.Id,
                c.UserId,
                c.Content,
                c.CreatedAt,
                c.IsEdited,
                c.EditedAt,
                c.DeletedAt
            })
            .ToListAsync(cancellationToken);

        foreach (var comment in comments)
        {
            history.Add(new TaskHistoryDto(
                Id: Guid.NewGuid(),
                TaskId: taskId,
                UserId: comment.UserId,
                UserName: null,
                Action: "CommentAdded",
                OldValue: null,
                NewValue: comment.Content,
                ChangedAt: comment.CreatedAt));

            if (comment.IsEdited && comment.EditedAt.HasValue)
            {
                history.Add(new TaskHistoryDto(
                    Id: Guid.NewGuid(),
                    TaskId: taskId,
                    UserId: comment.UserId,
                    UserName: null,
                    Action: "CommentEdited",
                    OldValue: null,
                    NewValue: comment.Content,
                    ChangedAt: comment.EditedAt.Value));
            }

            if (comment.DeletedAt.HasValue)
            {
                history.Add(new TaskHistoryDto(
                    Id: Guid.NewGuid(),
                    TaskId: taskId,
                    UserId: comment.UserId,
                    UserName: null,
                    Action: "CommentDeleted",
                    OldValue: comment.Content,
                    NewValue: null,
                    ChangedAt: comment.DeletedAt.Value));
            }
        }

        return history
            .OrderBy(h => h.ChangedAt)
            .ToList();
    }

    public async System.Threading.Tasks.Task<SearchTasksResponse> SearchTasksAsync(
        SearchTasksQuery query,
        CancellationToken cancellationToken)
    {
        var dbQuery = _context.Tasks
            .Where(t => t.OrganizationId == query.OrganizationId);

        if (query.TeamId.HasValue)
            dbQuery = dbQuery.Where(t => t.TeamId == query.TeamId.Value);

        if (query.AssigneeId.HasValue)
            dbQuery = dbQuery.Where(t => t.AssigneeId == query.AssigneeId.Value);

        if (query.Status.HasValue)
            dbQuery = dbQuery.Where(t => t.Status == query.Status.Value);

        if (query.Priority.HasValue)
            dbQuery = dbQuery.Where(t => t.Priority == query.Priority.Value);

        if (query.DueDateFrom.HasValue)
            dbQuery = dbQuery.Where(t => t.DueDate >= query.DueDateFrom.Value);

        if (query.DueDateTo.HasValue)
            dbQuery = dbQuery.Where(t => t.DueDate <= query.DueDateTo.Value);

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
            dbQuery = dbQuery.Where(t => t.Title.Value.Contains(query.SearchTerm) ||
                                    (t.Description != null && t.Description.Contains(query.SearchTerm)));

        var projectedQuery = dbQuery
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TaskSearchResultDto(
                t.Id.Value,
                t.Title.Value,
                t.Description,
                t.Status,
                t.Priority,
                t.AssigneeId,
                null, // AssigneeName - would need join with Users
                t.TeamId,
                null, // TeamName - would need join with Teams
                t.DueDate,
                t.CreatedAt
            ));

        var pagedTasks = await projectedQuery.ToPagedListAsync(
            query.PageNumber,
            query.PageSize,
            cancellationToken);

        return new SearchTasksResponse(
            pagedTasks.Items,
            pagedTasks.TotalCount,
            pagedTasks.PageNumber,
            pagedTasks.PageSize
        );
    }

    public async System.Threading.Tasks.Task<List<OverdueTaskDto>> GetOverdueTasksAsync(
        Guid organizationId,
        Guid? teamId,
        Guid? assigneeId,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var query = _context.Tasks
            .Where(t => t.OrganizationId == organizationId)
            .Where(t => t.DueDate.HasValue && t.DueDate.Value < now)
            .Where(t => t.Status != TaskStatusEnum.Done && t.Status != TaskStatusEnum.Cancelled);

        if (teamId.HasValue)
            query = query.Where(t => t.TeamId == teamId.Value);

        if (assigneeId.HasValue)
            query = query.Where(t => t.AssigneeId == assigneeId.Value);

        return await query
            .OrderBy(t => t.DueDate)
            .Select(t => new OverdueTaskDto(
                t.Id.Value,
                t.Title.Value,
                t.AssigneeId,
                null, // AssigneeName - would need join
                t.DueDate,
                (int)(now - t.DueDate!.Value).TotalDays
            ))
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<TaskStatisticsDto> GetTaskStatisticsAsync(
        Guid organizationId,
        Guid? teamId,
        CancellationToken cancellationToken)
    {
        var query = _context.Tasks
            .Where(t => t.OrganizationId == organizationId);

        if (teamId.HasValue)
            query = query.Where(t => t.TeamId == teamId.Value);

        var now = DateTime.UtcNow;
        var tasks = await query.ToListAsync(cancellationToken);

        var activeTasks = tasks.Where(t => t.Status != TaskStatusEnum.Done && t.Status != TaskStatusEnum.Cancelled);
        var totalTasks = tasks.Count;
        var todoTasks = tasks.Count(t => t.Status == TaskStatusEnum.ToDo);
        var inProgressTasks = tasks.Count(t => t.Status == TaskStatusEnum.InProgress);
        var doneTasks = tasks.Count(t => t.Status == TaskStatusEnum.Done);
        var cancelledTasks = tasks.Count(t => t.Status == TaskStatusEnum.Cancelled);
        var overdueTasks = activeTasks.Count(t => t.DueDate.HasValue && t.DueDate.Value < now);

        var todayEnd = now.Date.AddDays(1);
        var dueTodayTasks = activeTasks.Count(t => t.DueDate.HasValue &&
                                                    t.DueDate.Value >= now &&
                                                    t.DueDate.Value < todayEnd);

        var weekEnd = now.Date.AddDays(7);
        var dueThisWeekTasks = activeTasks.Count(t => t.DueDate.HasValue &&
                                                       t.DueDate.Value >= now &&
                                                       t.DueDate.Value < weekEnd);

        var tasksByPriority = tasks
                    .GroupBy(t => t.Priority.ToString())
                    .ToDictionary(g => g.Key, g => g.Count());

                return new TaskStatisticsDto(
                    totalTasks,
                    todoTasks,
                    inProgressTasks,
                    doneTasks,
                    cancelledTasks,
                    overdueTasks,
                    dueTodayTasks,
                    dueThisWeekTasks,
                    tasksByPriority
                );
            }

            public async System.Threading.Tasks.Task<IReadOnlyList<TaskListItemDto>> GetTasksByIdsAsync(
                    IReadOnlyList<Guid> taskIds,
                    CancellationToken cancellationToken = default)
                {
                    if (taskIds == null || taskIds.Count == 0)
                        return [];

                    var tasks = await _context.Tasks
                        .Where(t => taskIds.Contains(t.Id.Value))
                        .Select(t => new TaskListItemDto(
                            t.Id.Value,
                            t.OrganizationId,
                            t.TeamId,
                            t.Title.Value,
                            t.Status,
                            t.Priority,
                            t.AssigneeId,
                            null, // AssigneeName - would need join
                            t.DueDate,
                            t.CreatedAt
                        ))
                        .ToListAsync(cancellationToken);

                    return tasks;
                }
            }
