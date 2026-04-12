namespace BuildingBlocks.Outbox;

/// <summary>
/// Represents an outbox message that exceeded retry limits and was moved to dead letter storage.
/// </summary>
public sealed class OutboxDeadLetter
{
    public long Id { get; private set; }
    public Guid OriginalMessageId { get; private set; }
    public string AggregateType { get; private set; } = null!;
    public Guid AggregateId { get; private set; }
    public string EventType { get; private set; } = null!;
    public string EventData { get; private set; } = null!;
    public Guid? CorrelationId { get; private set; }
    public Guid? CausationId { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime FailedOnUtc { get; private set; }
    public string Error { get; private set; } = null!;
    public int RetryCount { get; private set; }

    private OutboxDeadLetter()
    {
    }

    public static OutboxDeadLetter FromOutboxMessage(OutboxMessage message, string error)
    {
        return new OutboxDeadLetter
        {
            OriginalMessageId = message.MessageId,
            AggregateType = message.AggregateType,
            AggregateId = message.AggregateId,
            EventType = message.EventType,
            EventData = message.EventData,
            CorrelationId = message.CorrelationId,
            CausationId = message.CausationId,
            CreatedOnUtc = message.CreatedOnUtc,
            FailedOnUtc = DateTime.UtcNow,
            Error = error,
            RetryCount = message.RetryCount
        };
    }
}
