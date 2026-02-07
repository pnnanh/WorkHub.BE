using GreenDonut;
using Tasks.Application.ReadStores;
using Tasks.Application.Queries.ListTasks;

namespace WebApi.GraphQL.DataLoaders;

/// <summary>
/// DataLoader for batch loading tasks
/// Prevents N+1 queries when loading multiple tasks
/// </summary>
public class TasksDataLoader : BatchDataLoader<Guid, TaskListItemDto>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public TasksDataLoader(
        IServiceScopeFactory scopeFactory,
        IBatchScheduler batchScheduler,
        DataLoaderOptions? options = null)
        : base(batchScheduler, options ?? new DataLoaderOptions())
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task<IReadOnlyDictionary<Guid, TaskListItemDto>> LoadBatchAsync(
        IReadOnlyList<Guid> taskIds,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var tasksReadStore = scope.ServiceProvider.GetRequiredService<ITasksReadStore>();

        var tasks = await tasksReadStore.GetTasksByIdsAsync(taskIds, cancellationToken);
        
        return tasks.ToDictionary(t => t.Id);
    }
}
