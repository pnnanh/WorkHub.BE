using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Queries.GetTaskHistory;

internal sealed class GetTaskHistoryQueryHandler 
    : IQueryHandler<GetTaskHistoryQuery, Result<List<TaskHistoryDto>>>
{
    private readonly ITaskRepository _taskRepository;

    public GetTaskHistoryQueryHandler(ITaskRepository taskRepository)
    {
        _taskRepository = taskRepository;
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
                Error.NotFound("Task.NotFound", "Task not found"));

        // In a real implementation, this would query a separate TaskHistory table
        // For now, return an empty list as a placeholder
        var history = new List<TaskHistoryDto>();

        return Result<List<TaskHistoryDto>>.Success(history);
    }
}
