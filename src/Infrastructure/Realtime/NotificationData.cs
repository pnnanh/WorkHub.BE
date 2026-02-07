namespace Infrastructure.Realtime;

/// <summary>
/// Generic notification data model for real-time push
/// Used to avoid circular dependencies between Infrastructure and Notifications modules
/// </summary>
public sealed record NotificationData
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public bool IsRead { get; init; }
    public DateTime CreatedAt { get; init; }
    public Dictionary<string, object>? Metadata { get; init; }
}
