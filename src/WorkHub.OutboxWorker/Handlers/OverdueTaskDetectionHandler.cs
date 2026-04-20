using BuildingBlocks.Domain;
using BuildingBlocks.ScheduledJobs;
using Microsoft.Extensions.Logging;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using Tasks.Application;
using Tasks.Domain.Repositories;

namespace WorkHub.OutboxWorker.Handlers;

/// <summary>
/// L-7: Overdue task detection scheduled job.
/// Runs periodically to find tasks that are past their due date and have not yet been
/// flagged. Raises <c>TaskOverdueDomainEvent</c> for each, enabling downstream handlers
/// (notifications, dashboard updates) to react idempotently.
/// The job is scheduled by inserting a recurring <c>ScheduledJob</c> row; the
/// <c>ScheduledJobProcessor</c> picks it up and invokes this handler.
/// </summary>
public sealed class OverdueTaskDetectionHandler : IScheduledJobHandler
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITasksUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<OverdueTaskDetectionHandler> _logger;

    public string JobType => JobTypes.OverdueTaskDetection;

    public OverdueTaskDetectionHandler(
        ITaskRepository taskRepository,
        ITasksUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        ILogger<OverdueTaskDetectionHandler> logger)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task HandleAsync(ScheduledJob job, CancellationToken cancellationToken = default)
    {
        var utcNow = _dateTimeProvider.UtcNow;

        _logger.LogInformation("Running overdue task detection at {UtcNow}", utcNow);

        // Process in batches of 500 to avoid loading the entire table
        var overdueTasks = await _taskRepository.GetOverdueAsync(utcNow, batchSize: 500, cancellationToken);

        if (overdueTasks.Count == 0)
        {
            _logger.LogDebug("No overdue tasks found");
            return;
        }

        _logger.LogInformation("Detected {Count} overdue tasks", overdueTasks.Count);

        foreach (var task in overdueTasks)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = task.MarkAsOverdue();
            if (result.IsFailure)
            {
                _logger.LogWarning(
                    "Could not mark task {TaskId} as overdue: {Error}",
                    task.Id.Value, result.Error.Message);
                continue;
            }

            await _taskRepository.UpdateAsync(task, cancellationToken);
        }

        // Persist all changes + domain events → outbox in a single transaction
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Overdue task detection completed. Flagged {Count} tasks",
            overdueTasks.Count);
    }
}
