namespace BuildingBlocks.Idempotency;

/// <summary>
/// Entity for tracking processed domain events
/// PLAN B: Prevents duplicate execution of event handlers (idempotency)
/// </summary>
public sealed class ProcessedMessage
{
    private const string DefaultHandlerType = "__default__";

    /// <summary>
    /// Composite key: MessageId + HandlerType
    /// </summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// MessageId from OutboxMessage (correlation key)
    /// </summary>
    public Guid MessageId { get; private set; }

    /// <summary>
    /// Handler type that processed this message (e.g., "TaskCreatedNotificationHandler")
    /// Allows same message to be processed by different handlers
    /// </summary>
    public string HandlerType { get; private set; } = null!;

    /// <summary>
    /// When the message was processed
    /// </summary>
    public DateTime ProcessedAt { get; private set; }

    /// <summary>
    /// Optional metadata (e.g., "NotificationId: abc-123")
    /// </summary>
    public string? Metadata { get; private set; }

    /// <summary>
    /// Error message if processing failed
    /// </summary>
    public string? Error { get; private set; }

    private ProcessedMessage() { } // EF Core

    public static ProcessedMessage CreateSuccess(
        Guid messageId,
        string? handlerType,
        string? metadata)
    {
        return new ProcessedMessage
        {
            Id = Guid.NewGuid(),
            MessageId = messageId,
            HandlerType = NormalizeHandlerType(handlerType),
            ProcessedAt = DateTime.UtcNow,
            Metadata = metadata,
            Error = null
        };
    }

    public static ProcessedMessage CreateFailure(
        Guid messageId,
        string? handlerType,
        string error)
    {
        return new ProcessedMessage
        {
            Id = Guid.NewGuid(),
            MessageId = messageId,
            HandlerType = NormalizeHandlerType(handlerType),
            ProcessedAt = DateTime.UtcNow,
            Metadata = null,
            Error = error
        };
    }

    private static string NormalizeHandlerType(string? handlerType)
    {
        return string.IsNullOrWhiteSpace(handlerType)
            ? DefaultHandlerType
            : handlerType.Trim();
    }
}
