using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Infrastructure.Search;
using Infrastructure.Search.Documents;
using Microsoft.Extensions.Logging;
using Tasks.Domain.Events;
using Tasks.Domain.Repositories;

namespace Tasks.Infrastructure.EventHandlers;

/// <summary>
/// L-3: Updates the Elasticsearch task document whenever a task is updated.
/// </summary>
public sealed class TaskUpdatedSearchIndexHandler
    : IdempotentDomainEventHandler<TaskUpdatedDomainEvent>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ISearchIndexService _searchIndexService;

    public TaskUpdatedSearchIndexHandler(
        IIdempotencyStore idempotencyStore,
        ITaskRepository taskRepository,
        ISearchIndexService searchIndexService,
        ILogger<TaskUpdatedSearchIndexHandler> logger)
        : base(idempotencyStore, logger)
    {
        _taskRepository = taskRepository;
        _searchIndexService = searchIndexService;
    }

    protected override async Task<string> HandleCoreAsync(
        TaskUpdatedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        var taskId = Tasks.Domain.Aggregates.TaskId.From(notification.TaskId);
        var task = await _taskRepository.GetByIdAsync(taskId, cancellationToken);

        if (task is null)
        {
            Logger.LogWarning("Task {TaskId} not found for search re-indexing", notification.TaskId);
            return notification.TaskId.ToString();
        }

        var document = new TaskSearchDocument
        {
            Id             = task.Id.Value.ToString(),
            OrganizationId = task.OrganizationId.ToString(),
            TeamId         = task.TeamId?.ToString(),
            Title          = task.Title.Value,
            Description    = task.Description,
            Status         = task.Status.ToString(),
            Priority       = task.Priority.ToString(),
            AssigneeId     = task.AssigneeId?.ToString(),
            CreatorId      = task.CreatorId.ToString(),
            DueDate        = task.DueDate,
            CreatedAt      = task.CreatedAt,
            UpdatedAt      = task.UpdatedAt,
            IsOverdue      = task.IsOverdue
        };

        await _searchIndexService.IndexDocumentAsync(
            TaskSearchDocument.IndexAlias,
            document.Id,
            document,
            cancellationToken);

        return document.Id;
    }
}
