namespace Meetings.Domain.ValueObjects;

/// <summary>
/// Value object containing parameters for creating a Meeting aggregate
/// </summary>
public sealed record CreateMeetingParams(
    Guid OrganizerId,
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    Guid? OrganizationId = null,
    Guid? TeamId = null,
    string? Description = null,
    string? Location = null,
    string? MeetingUrl = null,
    List<Guid>? AttendeeIds = null,
    bool RequiredAttendees = true
);
