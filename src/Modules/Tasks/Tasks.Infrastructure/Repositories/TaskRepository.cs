using Microsoft.EntityFrameworkCore;
using BuildingBlocks.Persistence;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Entities;
using Tasks.Domain.Repositories;
using Tasks.Infrastructure.EF;
using TaskAggregate = Tasks.Domain.Aggregates.Task;

namespace Tasks.Infrastructure.Repositories;

public sealed class TaskRepository : EfRepositoryBase<TaskAggregate, TasksDbContext>, ITaskRepository
{
    public TaskRepository(TasksDbContext context) : base(context) { }

    public async System.Threading.Tasks.Task<TaskAggregate?> GetByIdAsync(
        TaskId id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Tasks
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async System.Threading.Tasks.Task<TaskAggregate?> GetByIdWithBlockersAsync(
        TaskId id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Tasks
            .Include(t => t.Comments)
            .Include("_blockers")
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<TaskAggregate>> GetByIdsAsync(
        List<TaskId> ids,
        CancellationToken cancellationToken = default)
    {
        return await _context.Tasks
            .Include(t => t.Comments)
            .Where(t => ids.Contains(t.Id))
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<TaskAggregate>> GetByOrganizationIdAsync(
        Guid organizationId,
        int pageNumber = 1,
        int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        return await _context.Tasks
            .Where(t => t.OrganizationId == organizationId)
            .OrderByDescending(t => t.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<TaskAggregate>> GetByTeamIdAsync(
        Guid teamId,
        int pageNumber = 1,
        int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        return await _context.Tasks
            .Where(t => t.TeamId == teamId)
            .OrderByDescending(t => t.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<TaskAggregate>> GetByAssigneeIdAsync(
        Guid assigneeId,
        int pageNumber = 1,
        int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        return await _context.Tasks
            .Where(t => t.AssigneeId == assigneeId)
            .OrderByDescending(t => t.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public System.Threading.Tasks.Task AddAsync(
        TaskAggregate task,
        CancellationToken cancellationToken = default)
        => AddEntityAsync(task, cancellationToken);

    public System.Threading.Tasks.Task UpdateAsync(
        TaskAggregate task,
        CancellationToken cancellationToken = default)
        => UpdateEntityAsync(task);

    public async System.Threading.Tasks.Task<List<TaskAggregate>> GetOverdueAsync(
        DateTime utcNow,
        int batchSize = 500,
        CancellationToken cancellationToken = default)
    {
        return await _context.Tasks
            .Where(t =>
                t.DueDate.HasValue &&
                t.DueDate.Value < utcNow &&
                !t.IsOverdue &&
                t.Status != SharedKernel.Domain.Enums.TaskStatus.Done &&
                t.Status != SharedKernel.Domain.Enums.TaskStatus.Cancelled)
            .OrderBy(t => t.DueDate)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<IReadOnlyList<TaskDependency>> GetAllDependenciesAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        // Return all dependency rows for tasks in the given organization
        return await _context.TaskDependencies
            .Where(d => _context.Tasks.Any(t =>
                t.Id == TaskId.From(d.BlockedTaskId) &&
                t.OrganizationId == organizationId))
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<bool> ExistsByTitleAsync(
        Guid organizationId,
        string title,
        CancellationToken cancellationToken = default)
    {
        return await _context.Tasks
            .AnyAsync(t => t.OrganizationId == organizationId && t.Title.Value == title, cancellationToken);
    }
}
