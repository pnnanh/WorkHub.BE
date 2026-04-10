using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Tasks.Application.ReadStores;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Queries.GetTaskHistory;

internal sealed class GetTaskHistoryQueryHandler 
    : IQueryHandler<GetTaskHistoryQuery, Result<List<TaskHistoryDto>>>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITasksReadStore _readStore;

    public GetTaskHistoryQueryHandler(ITaskRepository taskRepository, ITasksReadStore readStore)
    {
        _taskRepository = taskRepository;
        _readStore = readStore;
    }

    public async Task<Result<List<TaskHistoryDto>>> Handle(
        GetTaskHistoryQuery request, 
        CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
            return Result<List<TaskHistoryDto>>.Failure(
                Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));

        var history = await _readStore.GetHistoryAsync(request.TaskId, cancellationToken);
        return Result<List<TaskHistoryDto>>.Success(history);
    }
}
