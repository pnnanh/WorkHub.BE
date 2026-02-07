using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace BuildingBlocks.Outbox;

/// <summary>
/// Service for processing outbox messages with parallel processing support
/// PLAN A: Infrastructure layer - stateless, no business logic
/// Should be called from a Worker Service (background job)
/// </summary>
public sealed class OutboxProcessor
{
    private readonly IOutboxRepository _outboxRepository;
    private readonly IPublisher _publisher;
    private readonly ILogger<OutboxProcessor> _logger;
    private readonly OutboxOptions _options;
    private readonly SemaphoreSlim _semaphore;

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
        
        // Limit concurrent processing to avoid overwhelming the system
        _semaphore = new SemaphoreSlim(_options.MaxDegreeOfParallelism);
    }

    /// <summary>
    /// Process batch of unprocessed outbox messages with parallel execution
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

        _logger.LogInformation(
            "Processing {Count} unprocessed outbox messages with parallelism {Parallelism}",
            messages.Count,
            _options.MaxDegreeOfParallelism);

        // Process messages in parallel with controlled concurrency
        await Parallel.ForEachAsync(
            messages,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = _options.MaxDegreeOfParallelism,
                CancellationToken = cancellationToken
            },
            async (message, ct) =>
            {
                await _semaphore.WaitAsync(ct);
                try
                {
                    await ProcessSingleMessageAsync(message, ct);
                }
                finally
                {
                    _semaphore.Release();
                }
            });

        _logger.LogInformation("Completed processing outbox batch");
    }

    /// <summary>
    /// Process a single outbox message
    /// </summary>
    private async Task ProcessSingleMessageAsync(
        OutboxMessage message,
        CancellationToken cancellationToken)
    {
        // Skip if exceeded max retries (poison message)
        if (message.RetryCount >= _options.MaxRetryAttempts)
        {
            _logger.LogCritical(
                "Poison message detected: {MessageId} exceeded {MaxRetries} retry attempts. " +
                "Manual intervention required. AggregateId: {AggregateId}, EventType: {EventType}",
                message.MessageId,
                _options.MaxRetryAttempts,
                message.AggregateId,
                message.EventType);

            // Don't update - leave for manual review
            return;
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
                "Failed to publish message {MessageId} (attempt {Attempt}/{MaxRetries}). " +
                "EventType: {EventType}, AggregateId: {AggregateId}",
                message.MessageId,
                message.RetryCount + 1,
                _options.MaxRetryAttempts,
                message.EventType,
                message.AggregateId);

            message.MarkAsFailed(ex.Message);
        }
        finally
        {
            await _outboxRepository.UpdateAsync(message, cancellationToken);
        }
    }

    /// <summary>
    /// Publish a single outbox message via MediatR
    /// This triggers in-process handlers for the domain event
    /// </summary>
    private async Task PublishMessageAsync(
        OutboxMessage message,
        CancellationToken cancellationToken)
    {
        var eventType = Type.GetType(message.EventType);
        if (eventType is null)
        {
            throw new InvalidOperationException(
                $"Event type '{message.EventType}' not found. " +
                $"Ensure the assembly containing this type is loaded.");
        }

        var domainEvent = JsonSerializer.Deserialize(message.EventData, eventType);
        if (domainEvent is null)
        {
            throw new InvalidOperationException(
                $"Failed to deserialize event data for type '{message.EventType}'. " +
                $"Data: {message.EventData}");
        }

        // Publish via MediatR - triggers all registered handlers
        // NOTE: Handlers must be idempotent as messages may be retried
        await _publisher.Publish(domainEvent, cancellationToken);
    }

    /// <summary>
    /// Clean up old processed messages to prevent table bloat
    /// </summary>
    public async Task CleanupAsync(CancellationToken cancellationToken = default)
    {
        var deleted = await _outboxRepository.DeleteProcessedOlderThanAsync(
            _options.CleanupRetentionDays,
            cancellationToken);

        if (deleted > 0)
        {
            _logger.LogInformation(
                "Cleaned up {Count} processed outbox messages older than {Days} days",
                deleted,
                _options.CleanupRetentionDays);
        }
    }
}


