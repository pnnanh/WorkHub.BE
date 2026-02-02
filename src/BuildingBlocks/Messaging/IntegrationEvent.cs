namespace BuildingBlocks.Messaging;

/// <summary>
/// Base class for integration events that are published across service boundaries
/// </summary>
public abstract record IntegrationEvent
{
    /// <summary>
    /// Unique identifier for this event instance
    /// </summary>
    public Guid EventId { get; init; } = Guid.NewGuid();

    /// <summary>
    /// When the event occurred
    /// </summary>
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Correlation ID for tracing across services
    /// </summary>
    public string? CorrelationId { get; init; }

    /// <summary>
    /// The type name of the event for routing
    /// </summary>
    public string EventType => GetType().Name;
}

/// <summary>
/// Base class for commands that are sent to a specific handler
/// </summary>
public abstract record IntegrationCommand
{
    /// <summary>
    /// Unique identifier for this command instance
    /// </summary>
    public Guid CommandId { get; init; } = Guid.NewGuid();

    /// <summary>
    /// When the command was created
    /// </summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Correlation ID for tracing
    /// </summary>
    public string? CorrelationId { get; init; }
}
