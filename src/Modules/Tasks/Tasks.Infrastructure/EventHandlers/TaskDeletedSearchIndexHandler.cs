using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Infrastructure.Search;
using Infrastructure.Search.Documents;
using Microsoft.Extensions.Logging;
using Tasks.Domain.Events;

namespace Tasks.Infrastructure.EventHandlers;

/// <summary>
/// L-3: Removes the task document from Elasticsearch when it is soft-deleted.
/// </summary>
public sealed class TaskDeletedSearchIndexHandler
    : IdempotentDomainEventHandler<TaskDeletedDomainEvent>
{
    private readonly ISearchIndexService _searchIndexService;

    public TaskDeletedSearchIndexHandler(
        IIdempotencyStore idempotencyStore,
        ISearchIndexService searchIndexService,
        ILogger<TaskDeletedSearchIndexHandler> logger)
        : base(idempotencyStore, logger)
    {
        _searchIndexService = searchIndexService;
    }

    protected override async Task<string> HandleCoreAsync(
        TaskDeletedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        var deleted = await _searchIndexService.DeleteDocumentAsync(
            TaskSearchDocument.IndexAlias,
            notification.TaskId.ToString(),
            cancellationToken);

        if (!deleted)
        {
            Logger.LogWarning(
                "Failed to remove task {TaskId} from search index", notification.TaskId);
        }

        return notification.TaskId.ToString();
    }
}
