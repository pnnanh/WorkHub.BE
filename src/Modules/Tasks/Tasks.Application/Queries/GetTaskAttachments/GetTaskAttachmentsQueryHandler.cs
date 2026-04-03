using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Queries.GetTaskAttachments;

internal sealed class GetTaskAttachmentsQueryHandler 
    : IQueryHandler<GetTaskAttachmentsQuery, Result<List<TaskAttachmentDto>>>
{
    private readonly ITaskRepository _taskRepository;

    public GetTaskAttachmentsQueryHandler(ITaskRepository taskRepository)
    {
        _taskRepository = taskRepository;
    }

    public async Task<Result<List<TaskAttachmentDto>>> Handle(
        GetTaskAttachmentsQuery request, 
        CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
            return Result<List<TaskAttachmentDto>>.Failure(
                Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));

        // In a real implementation, this would query the FileStorage module
        // to get files related to this task
        var attachments = new List<TaskAttachmentDto>();

        return Result<List<TaskAttachmentDto>>.Success(attachments);
    }
}
