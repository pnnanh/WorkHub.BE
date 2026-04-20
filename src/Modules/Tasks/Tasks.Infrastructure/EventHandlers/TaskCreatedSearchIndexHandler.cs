using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Infrastructure.Search;
using Infrastructure.Search.Documents;
using Microsoft.Extensions.Logging;
using Tasks.Domain.Events;
using Tasks.Domain.Repositories;

namespace Tasks.Infrastructure.EventHandlers;

/// <summary>
/// L-3: Indexes a task into Elasticsearch when it is created or updated.
/// Uses <see cref="IdempotentDomainEventHandler{TEvent}"/> to handle retries safely.
/// </summary>
public sealed class TaskCreatedSearchIndexHandler
    : IdempotentDomainEventHandler<TaskCreatedDomainEvent>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ISearchIndexService _searchIndexService;

    public TaskCreatedSearchIndexHandler(
        IIdempotencyStore idempotencyStore,
        ITaskRepository taskRepository,
        ISearchIndexService searchIndexService,
        ILogger<TaskCreatedSearchIndexHandler> logger)
        : base(idempotencyStore, logger)
    {
        _taskRepository = taskRepository;
        _searchIndexService = searchIndexService;
    }

    protected override async Task<string> HandleCoreAsync(
        TaskCreatedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        var taskId = Tasks.Domain.Aggregates.TaskId.From(notification.TaskId);
        var task = await _taskRepository.GetByIdAsync(taskId, cancellationToken);

        if (task is null)
        {
            Logger.LogWarning("Task {TaskId} not found for search indexing", notification.TaskId);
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
