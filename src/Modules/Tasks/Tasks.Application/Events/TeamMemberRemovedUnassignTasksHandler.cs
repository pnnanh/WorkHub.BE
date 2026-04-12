using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Events;

public sealed class TeamMemberRemovedUnassignTasksHandler : IdempotentDomainEventHandler<TeamMemberRemovedIntegrationEvent>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITasksUnitOfWork _unitOfWork;

    public TeamMemberRemovedUnassignTasksHandler(
        ITaskRepository taskRepository,
        ITasksUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<TeamMemberRemovedUnassignTasksHandler> logger)
        : base(idempotency, logger)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(TeamMemberRemovedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var tasks = await _taskRepository.GetByAssigneeIdAsync(notification.UserId, pageNumber: 1, pageSize: int.MaxValue, cancellationToken);
        var unassignedCount = 0;

        foreach (var task in tasks.Where(t => t.TeamId == notification.TeamId))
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
            "Unassigned {TaskCount} team tasks for removed member {UserId} in team {TeamId}",
            unassignedCount,
            notification.UserId,
            notification.TeamId);

        return $"TeamId: {notification.TeamId}, UserId: {notification.UserId}, TasksUnassigned: {unassignedCount}";
    }
}