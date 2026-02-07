using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Tasks.Application.ReadStores;
using Meetings.Application.ReadStores;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace Infrastructure.Caching;

/// <summary>
/// Background service to warm critical caches at startup
/// </summary>
public sealed class CacheWarmupHostedService : BackgroundService
{
    private readonly ITasksReadStore _tasksReadStore;
    private readonly IMeetingReadStore _meetingReadStore;
    private readonly ILogger<CacheWarmupHostedService> _logger;

    public CacheWarmupHostedService(
        ITasksReadStore tasksReadStore,
        IMeetingReadStore meetingReadStore,
        ILogger<CacheWarmupHostedService> logger)
    {
        _tasksReadStore = tasksReadStore;
        _meetingReadStore = meetingReadStore;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            _logger.LogInformation("Starting cache warmup");

            await WarmupTasksAsync(stoppingToken);

            _logger.LogInformation("Cache warmup completed");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache warmup failed");
        }

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task WarmupTasksAsync(CancellationToken ct)
    {
        var statuses = new[]
        {
            TaskStatusEnum.InProgress,
            TaskStatusEnum.ToDo
        };

        foreach (var status in statuses)
        {
            await _tasksReadStore.GetTasksAsync(
                organizationId: null,
                teamId: null,
                status: status,
                priority: null,
                pageNumber: 1,
                pageSize: 20,
                cancellationToken: ct);
        }

        _logger.LogInformation("Warmup tasks cache completed");
    }
}
