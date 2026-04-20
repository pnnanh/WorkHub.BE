using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Chat.Domain.Events;
using Infrastructure.Search;
using Infrastructure.Search.Documents;
using Microsoft.Extensions.Logging;

namespace Chat.Infrastructure.EventHandlers;

/// <summary>
/// L-3: Indexes a chat message into Elasticsearch when it is sent.
/// </summary>
public sealed class MessageSentSearchIndexHandler
    : IdempotentDomainEventHandler<MessageSentDomainEvent>
{
    private readonly ISearchIndexService _searchIndexService;

    public MessageSentSearchIndexHandler(
        IIdempotencyStore idempotencyStore,
        ISearchIndexService searchIndexService,
        ILogger<MessageSentSearchIndexHandler> logger)
        : base(idempotencyStore, logger)
    {
        _searchIndexService = searchIndexService;
    }

    protected override async Task<string> HandleCoreAsync(
        MessageSentDomainEvent notification,
        CancellationToken cancellationToken)
    {
        var document = new MessageSearchDocument
        {
            Id       = notification.MessageId.ToString(),
            RoomId   = notification.ChatRoomId.ToString(),
            SenderId = notification.SenderId.ToString(),
            Content  = notification.Content,
            SentAt   = DateTime.UtcNow
        };

        var success = await _searchIndexService.IndexDocumentAsync(
            MessageSearchDocument.IndexAlias,
            document.Id,
            document,
            cancellationToken);

        if (!success)
        {
            Logger.LogWarning(
                "Failed to index message {MessageId} in chat room {RoomId}",
                notification.MessageId, notification.ChatRoomId);
        }

        return document.Id;
    }
}
