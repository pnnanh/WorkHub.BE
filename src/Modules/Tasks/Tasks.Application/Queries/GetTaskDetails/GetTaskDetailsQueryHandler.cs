using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Queries.GetTaskDetails;

internal sealed class GetTaskDetailsQueryHandler
    : IQueryHandler<GetTaskDetailsQuery, Result<TaskDetailsDto>>
{
    private readonly ITaskRepository _taskRepository;

    public GetTaskDetailsQueryHandler(ITaskRepository taskRepository)
    {
        _taskRepository = taskRepository;
    }

    public async Task<Result<TaskDetailsDto>> Handle(
        GetTaskDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
        {
            return Result<TaskDetailsDto>.Failure(
                Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));
        }

        var dto = new TaskDetailsDto(
            task.Id.Value,
            task.OrganizationId,
            task.TeamId,
            task.Title.Value,
            task.Description,
            task.Status,
            task.Priority,
            task.CreatorId,
            "", // CreatorName - will need to join with Users
            task.AssigneeId,
            "", // AssigneeName - will need to join with Users
            task.DueDate,
            task.CompletedAt,
            task.Comments.Count,
            task.CreatedAt,
            task.UpdatedAt);

        return Result<TaskDetailsDto>.Success(dto);
    }
}
