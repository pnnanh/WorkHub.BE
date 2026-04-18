using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Queries.GetTaskAttachments;

internal sealed class GetTaskAttachmentsQueryHandler 
    : IQueryHandler<GetTaskAttachmentsQuery, Result<List<TaskAttachmentDto>>>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public GetTaskAttachmentsQueryHandler(
        ITaskRepository taskRepository,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _taskRepository = taskRepository;
        _currentUserService = currentUserService;
        _orgMembershipService = orgMembershipService;
    }

    public async Task<Result<List<TaskAttachmentDto>>> Handle(
        GetTaskAttachmentsQuery request, 
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<TaskAttachmentDto>>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
            return Result<List<TaskAttachmentDto>>.Failure(
                Error.NotFound(ErrorCodes.TaskNotFound, "Task not found"));

        if (!await _orgMembershipService.IsUserMemberOfOrganizationAsync(task.OrganizationId, currentUserId, cancellationToken))
            return Result<List<TaskAttachmentDto>>.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "You do not have access to this task"));

        // In a real implementation, this would query the FileStorage module
        // to get files related to this task
        var attachments = new List<TaskAttachmentDto>();

        return Result<List<TaskAttachmentDto>>.Success(attachments);
    }
}
