namespace Meetings.API.Requests;

public sealed record AddAgendaItemRequest(
    string Title,
    string? Description,
    int DurationMinutes);
