using Microsoft.EntityFrameworkCore;
using Tasks.Application.Queries.SearchTasks;
using Tasks.Application.ReadStores;
using Tasks.Infrastructure.EF;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace Tasks.Infrastructure.ReadStores;

public sealed class TaskReadStore : ITaskReadStore
{
    private readonly TasksDbContext _context;

    public TaskReadStore(TasksDbContext context)
    {
        _context = context;
    }

    public async Task<SearchTasksResponse> SearchTasksAsync(SearchTasksQuery query, CancellationToken cancellationToken)
    {
        var dbQuery = _context.Tasks
            .Where(t => t.OrganizationId == query.OrganizationId);

        // Apply filters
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

    public async Task<List<OverdueTaskDto>> GetOverdueTasksAsync(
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

    public async Task<TaskStatisticsDto> GetTaskStatisticsAsync(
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
}
