using BuildingBlocks.Domain;
using BuildingBlocks.Idempotency;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.IntegrationEvents;

public abstract class IdempotentDomainEventHandler<TEvent> : INotificationHandler<TEvent>
    where TEvent : IDomainEvent
{
    private readonly IIdempotencyStore _idempotency;
    protected readonly ILogger Logger;

    protected IdempotentDomainEventHandler(
        IIdempotencyStore idempotency,
        ILogger logger)
    {
        _idempotency = idempotency;
        Logger = logger;
    }

    public async Task Handle(TEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = GetHandlerKey(notification);

        try
        {
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                Logger.LogInformation(
                    "Duplicate {EventType} event {MessageId}, skipping",
                    typeof(TEvent).Name,
                    messageId);
                return;
            }

            var metadata = await HandleCoreAsync(notification, cancellationToken);

            await _idempotency.MarkAsProcessedAsync(
                messageId,
                handlerType,
                metadata,
                cancellationToken);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex,
                "Failed to handle {EventType} event {MessageId}",
                typeof(TEvent).Name,
                messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }

    protected virtual string GetHandlerKey(TEvent notification) => GetType().Name;

    protected abstract Task<string> HandleCoreAsync(TEvent notification, CancellationToken cancellationToken);
}