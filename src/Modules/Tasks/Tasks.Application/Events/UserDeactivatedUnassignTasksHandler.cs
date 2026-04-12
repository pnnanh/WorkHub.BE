using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Events;

public sealed class UserDeactivatedUnassignTasksHandler : IdempotentDomainEventHandler<UserDeactivatedIntegrationEvent>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITasksUnitOfWork _unitOfWork;

    public UserDeactivatedUnassignTasksHandler(
        ITaskRepository taskRepository,
        ITasksUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<UserDeactivatedUnassignTasksHandler> logger)
        : base(idempotency, logger)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(UserDeactivatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var tasks = await _taskRepository.GetByAssigneeIdAsync(notification.UserId, pageNumber: 1, pageSize: int.MaxValue, cancellationToken);
        var unassignedCount = 0;

        foreach (var task in tasks)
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
            "Unassigned {TaskCount} tasks for deactivated user {UserId}",
            unassignedCount,
            notification.UserId);

        return $"UserId: {notification.UserId}, TasksUnassigned: {unassignedCount}";
    }
}