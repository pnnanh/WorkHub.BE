using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Events;

public sealed class OrganizationArchivedCancelTasksHandler : IdempotentDomainEventHandler<OrganizationArchivedIntegrationEvent>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITasksUnitOfWork _unitOfWork;

    public OrganizationArchivedCancelTasksHandler(
        ITaskRepository taskRepository,
        ITasksUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<OrganizationArchivedCancelTasksHandler> logger)
        : base(idempotency, logger)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(OrganizationArchivedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var tasks = await _taskRepository.GetByOrganizationIdAsync(notification.OrganizationId, pageNumber: 1, pageSize: int.MaxValue, cancellationToken);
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
            "Cancelled {TaskCount} tasks for archived organization {OrganizationId}",
            cancelledCount,
            notification.OrganizationId);

        return $"OrganizationId: {notification.OrganizationId}, TasksCancelled: {cancelledCount}";
    }
}