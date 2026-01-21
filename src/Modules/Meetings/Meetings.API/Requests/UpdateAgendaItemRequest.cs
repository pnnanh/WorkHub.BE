namespace Meetings.API.Requests;

public sealed class UpdateAgendaItemRequest
{
    public string Title { get; init; } = null!;
    public string? Description { get; init; }
    public int DurationMinutes { get; init; }
}
