using Tasks.Domain.Aggregates;
using Tasks.Domain.Entities;
using TaskAggregate = Tasks.Domain.Aggregates.Task;

namespace Tasks.Domain.Repositories;

public interface ITaskRepository
{
    System.Threading.Tasks.Task<TaskAggregate?> GetByIdAsync(TaskId id, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<TaskAggregate?> GetByIdWithBlockersAsync(TaskId id, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<TaskAggregate>> GetByIdsAsync(List<TaskId> ids, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<TaskAggregate>> GetByOrganizationIdAsync(Guid organizationId, int pageNumber = 1, int pageSize = 100, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<TaskAggregate>> GetByTeamIdAsync(Guid teamId, int pageNumber = 1, int pageSize = 100, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<TaskAggregate>> GetByAssigneeIdAsync(Guid assigneeId, int pageNumber = 1, int pageSize = 100, CancellationToken cancellationToken = default);
    /// <summary>
    /// Get tasks that are past their due date, not yet completed/cancelled, and not yet flagged overdue.
    /// Used by the overdue detection scheduled job.
    /// </summary>
    System.Threading.Tasks.Task<List<TaskAggregate>> GetOverdueAsync(DateTime utcNow, int batchSize = 500, CancellationToken cancellationToken = default);
    /// <summary>
    /// Get all task dependency rows for a given organization. Used for DAG cycle detection.
    /// </summary>
    System.Threading.Tasks.Task<IReadOnlyList<TaskDependency>> GetAllDependenciesAsync(Guid organizationId, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task AddAsync(TaskAggregate task, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task UpdateAsync(TaskAggregate task, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<bool> ExistsByTitleAsync(Guid organizationId, string title, CancellationToken cancellationToken = default);
}

