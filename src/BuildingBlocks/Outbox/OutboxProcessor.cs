using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace BuildingBlocks.Outbox;

/// <summary>
/// Service for processing outbox messages
/// PLAN A: Infrastructure layer - stateless, no business logic
/// Should be called from a Worker Service (background job)
/// </summary>
public sealed class OutboxProcessor
{
    private readonly IOutboxRepository _outboxRepository;
    private readonly IPublisher _publisher;
    private readonly ILogger<OutboxProcessor> _logger;
    private readonly OutboxOptions _options;

    public OutboxProcessor(
        IOutboxRepository outboxRepository,
        IPublisher publisher,
        IOptions<OutboxOptions> options,
        ILogger<OutboxProcessor> logger)
    {
        _outboxRepository = outboxRepository;
        _publisher = publisher;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Process batch of unprocessed outbox messages
    /// </summary>
    public async Task ProcessAsync(CancellationToken cancellationToken = default)
    {
        var messages = await _outboxRepository.GetUnprocessedAsync(
            _options.BatchSize, 
            cancellationToken);

        if (!messages.Any())
        {
            _logger.LogDebug("No unprocessed outbox messages found");
            return;
        }

        _logger.LogInformation("Processing {Count} unprocessed outbox messages", messages.Count);

        foreach (var message in messages)
        {
            // Skip if exceeded max retries
            if (message.RetryCount >= _options.MaxRetryAttempts)
            {
                _logger.LogCritical(
                    "Poison message detected: {MessageId} exceeded {MaxRetries} retry attempts. Manual intervention required.",
                    message.MessageId,
                    _options.MaxRetryAttempts);
                continue;
            }

            try
            {
                await PublishMessageAsync(message, cancellationToken);
                message.MarkAsProcessed();
                
                _logger.LogInformation(
                    "Published message {MessageId} of type {EventType} for aggregate {AggregateId}",
                    message.MessageId,
                    message.EventType,
                    message.AggregateId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to publish message {MessageId} (attempt {Attempt}/{MaxRetries})",
                    message.MessageId,
                    message.RetryCount + 1,
                    _options.MaxRetryAttempts);
                
                message.MarkAsFailed(ex.Message);
            }

            await _outboxRepository.UpdateAsync(message, cancellationToken);
        }
    }

    /// <summary>
    /// Publish a single outbox message via MediatR
    /// </summary>
    private async Task PublishMessageAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        var eventType = Type.GetType(message.EventType);
        if (eventType is null)
        {
            throw new InvalidOperationException(
                $"Event type '{message.EventType}' not found. Ensure assembly is loaded.");
        }

        var domainEvent = JsonSerializer.Deserialize(message.EventData, eventType);
        if (domainEvent is null)
        {
            throw new InvalidOperationException(
                $"Failed to deserialize event data for type '{message.EventType}'");
        }

        // Publish via MediatR - consumers must be idempotent
        await _publisher.Publish(domainEvent, cancellationToken);
    }

    /// <summary>
    /// Clean up old processed messages
    /// </summary>
    public async Task CleanupAsync(CancellationToken cancellationToken = default)
    {
        var deleted = await _outboxRepository.DeleteProcessedOlderThanAsync(
            _options.CleanupRetentionDays,
            cancellationToken);

        if (deleted > 0)
        {
            _logger.LogInformation("Cleaned up {Count} old outbox messages", deleted);
        }
    }
}

