namespace Infrastructure.Search.Documents;

/// <summary>
/// Elasticsearch document model for a chat message.
/// </summary>
public sealed class MessageSearchDocument
{
    public string Id { get; init; } = string.Empty;
    public string RoomId { get; init; } = string.Empty;
    public string SenderId { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public DateTime SentAt { get; init; }

    public static string IndexAlias => "messages";
}
