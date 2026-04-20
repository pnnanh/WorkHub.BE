namespace BuildingBlocks.Outbox;

/// <summary>
/// Priority levels for outbox message processing.
/// Higher values are processed before lower values within the same batch.
/// </summary>
public enum OutboxPriority
{
    /// <summary>
    /// Standard business events (default).
    /// </summary>
    Normal = 0,

    /// <summary>
    /// Important business events (notifications, reminders).
    /// </summary>
    High = 1,

    /// <summary>
    /// Security and compliance events (password reset, auth revocation, billing).
    /// These skip ahead of bulk events.
    /// </summary>
    Critical = 2
}
