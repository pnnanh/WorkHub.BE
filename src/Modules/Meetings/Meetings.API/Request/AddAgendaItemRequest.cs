namespace Meetings.API.Request;

public sealed record AddAgendaItemRequest(
    string Title,
    string? Description,
    int DurationMinutes);
