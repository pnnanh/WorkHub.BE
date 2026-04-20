namespace Infrastructure.Search.Documents;

/// <summary>
/// Elasticsearch document model for a task. Kept flat and DTO-only to decouple from the domain.
/// </summary>
public sealed class TaskSearchDocument
{
    public string Id { get; init; } = string.Empty;
    public string OrganizationId { get; init; } = string.Empty;
    public string? TeamId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string Status { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public string? AssigneeId { get; init; }
    public string CreatorId { get; init; } = string.Empty;
    public DateTime? DueDate { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public bool IsOverdue { get; init; }

    public static string IndexAlias => "tasks";
}
