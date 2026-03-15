using Microsoft.EntityFrameworkCore;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;
using Tasks.Infrastructure.EF;
using TaskAggregate = Tasks.Domain.Aggregates.Task;

namespace Tasks.Infrastructure.Repositories;

public sealed class TaskRepository : ITaskRepository
{
    private readonly TasksDbContext _context;

    public TaskRepository(TasksDbContext context)
    {
        _context = context;
    }

    public async System.Threading.Tasks.Task<TaskAggregate?> GetByIdAsync(
        TaskId id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Tasks
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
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

    public async System.Threading.Tasks.Task AddAsync(
        TaskAggregate task,
        CancellationToken cancellationToken = default)
    {
        await _context.Tasks.AddAsync(task, cancellationToken);
    }

    public System.Threading.Tasks.Task UpdateAsync(
        TaskAggregate task,
        CancellationToken cancellationToken = default)
    {
        _context.Tasks.Update(task);
        return System.Threading.Tasks.Task.CompletedTask;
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
