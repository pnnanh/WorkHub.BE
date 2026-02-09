using BuildingBlocks.Pagination;
using Microsoft.EntityFrameworkCore;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;
using Tasks.Application.Queries.GetTaskComments;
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

    public TasksReadStore(TasksDbContext context)
    {
        _context = context;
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

        // ? Use projection instead of Include to avoid N+1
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
        var query = _context.TaskComments
            .Where(c => Microsoft.EntityFrameworkCore.EF.Property<Guid>(c, "TaskId_FK") == taskId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new TaskCommentDto(
                c.Id,
                c.UserId,
                "", // UserName - will need to join with Users
                c.Content,
                c.CreatedAt));

        return await query.ToPagedListAsync(pageNumber, pageSize, cancellationToken);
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

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        var tasks = await dbQuery
            .OrderByDescending(t => t.CreatedAt)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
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
            ))
            .ToListAsync(cancellationToken);

        return new SearchTasksResponse(
            tasks,
            totalCount,
            query.PageNumber,
            query.PageSize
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

        var totalTasks = tasks.Count;
        var todoTasks = tasks.Count(t => t.Status == TaskStatusEnum.ToDo);
        var inProgressTasks = tasks.Count(t => t.Status == TaskStatusEnum.InProgress);
        var doneTasks = tasks.Count(t => t.Status == TaskStatusEnum.Done);
        var cancelledTasks = tasks.Count(t => t.Status == TaskStatusEnum.Cancelled);
        var overdueTasks = tasks.Count(t => t.DueDate.HasValue &&
                                            t.DueDate.Value < now &&
                                            t.Status != TaskStatusEnum.Done &&
                                            t.Status != TaskStatusEnum.Cancelled);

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
