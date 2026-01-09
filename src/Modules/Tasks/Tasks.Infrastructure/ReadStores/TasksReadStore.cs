using BuildingBlocks.Pagination;
using Microsoft.EntityFrameworkCore;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;
using Tasks.Application.Queries.GetTaskComments;
using Tasks.Application.Queries.ListTasks;
using Tasks.Application.ReadStores;
using Tasks.Infrastructure.EF;

namespace Tasks.Infrastructure.ReadStores;

public sealed class TasksReadStore : ITasksReadStore
{
    private readonly TasksDbContext _context;

    public TasksReadStore(TasksDbContext context)
    {
        _context = context;
    }

    public async System.Threading.Tasks.Task<PagedList<TaskListItemDto>> GetTasksAsync(
        Guid? organizationId,
        Guid? teamId,
        TaskStatusEnum? status,
        TaskPriorityEnum? priority,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Tasks.AsQueryable();

        if (organizationId.HasValue)
        {
            query = query.Where(t => t.OrganizationId == organizationId.Value);
        }

        if (teamId.HasValue)
        {
            query = query.Where(t => t.TeamId == teamId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(t => t.Priority == priority.Value);
        }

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
                "", // AssigneeName - will need to join with Users
                t.DueDate,
                t.CreatedAt));

        return await result.ToPagedListAsync(pageNumber, pageSize, cancellationToken);
    }

    public async System.Threading.Tasks.Task<PagedList<TaskListItemDto>> GetUserTasksAsync(
        Guid userId,
        TaskStatusEnum? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Tasks
            .Where(t => t.AssigneeId == userId || t.CreatorId == userId);

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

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
                "", // AssigneeName - will need to join with Users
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
}
