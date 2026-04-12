using Tasks.Domain.Aggregates;
using TaskAggregate = Tasks.Domain.Aggregates.Task;

namespace Tasks.Domain.Repositories;

public interface ITaskRepository
{
    System.Threading.Tasks.Task<TaskAggregate?> GetByIdAsync(TaskId id, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<TaskAggregate>> GetByIdsAsync(List<TaskId> ids, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<TaskAggregate>> GetByOrganizationIdAsync(Guid organizationId, int pageNumber = 1, int pageSize = 100, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<TaskAggregate>> GetByTeamIdAsync(Guid teamId, int pageNumber = 1, int pageSize = 100, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<TaskAggregate>> GetByAssigneeIdAsync(Guid assigneeId, int pageNumber = 1, int pageSize = 100, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task AddAsync(TaskAggregate task, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task UpdateAsync(TaskAggregate task, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<bool> ExistsByTitleAsync(Guid organizationId, string title, CancellationToken cancellationToken = default);
}

