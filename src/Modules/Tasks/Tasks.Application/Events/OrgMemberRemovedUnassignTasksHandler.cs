using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Events;

public sealed class OrgMemberRemovedUnassignTasksHandler : IdempotentDomainEventHandler<MemberRemovedFromOrganizationIntegrationEvent>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITasksUnitOfWork _unitOfWork;

    public OrgMemberRemovedUnassignTasksHandler(
        ITaskRepository taskRepository,
        ITasksUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<OrgMemberRemovedUnassignTasksHandler> logger)
        : base(idempotency, logger)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(MemberRemovedFromOrganizationIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var tasks = await _taskRepository.GetByOrganizationIdAsync(notification.OrganizationId, pageNumber: 1, pageSize: int.MaxValue, cancellationToken);
        var unassignedCount = 0;

        foreach (var task in tasks.Where(t => t.AssigneeId == notification.UserId))
        {
            var result = task.Unassign();
            if (result.IsSuccess)
            {
                unassignedCount++;
            }
        }

        if (unassignedCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        Logger.LogInformation(
            "Unassigned {TaskCount} organization tasks for removed member {UserId} in organization {OrganizationId}",
            unassignedCount,
            notification.UserId,
            notification.OrganizationId);

        return $"OrganizationId: {notification.OrganizationId}, UserId: {notification.UserId}, TasksUnassigned: {unassignedCount}";
    }
}