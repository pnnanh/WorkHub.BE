namespace Meetings.API.Requests;

public sealed record UpdateMeetingRequest(
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    string? Location,
    string? MeetingUrl
);
