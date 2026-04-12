using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Events;

public sealed class TeamArchivedCancelTasksHandler : IdempotentDomainEventHandler<TeamArchivedIntegrationEvent>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITasksUnitOfWork _unitOfWork;

    public TeamArchivedCancelTasksHandler(
        ITaskRepository taskRepository,
        ITasksUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<TeamArchivedCancelTasksHandler> logger)
        : base(idempotency, logger)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(TeamArchivedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var tasks = await _taskRepository.GetByTeamIdAsync(notification.TeamId, pageNumber: 1, pageSize: int.MaxValue, cancellationToken);
        var cancelledCount = 0;

        foreach (var task in tasks)
        {
            var result = task.CancelForSystem();
            if (result.IsSuccess)
            {
                cancelledCount++;
            }
        }

        if (cancelledCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        Logger.LogInformation(
            "Cancelled {TaskCount} tasks for archived team {TeamId}",
            cancelledCount,
            notification.TeamId);

        return $"TeamId: {notification.TeamId}, TasksCancelled: {cancelledCount}";
    }
}