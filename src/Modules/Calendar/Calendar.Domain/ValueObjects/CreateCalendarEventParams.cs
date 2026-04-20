using SharedKernel.Domain.Enums;

namespace Calendar.Domain.ValueObjects;

/// <summary>
/// Value object containing parameters for creating a CalendarEvent aggregate
/// </summary>
public sealed record CreateCalendarEventParams(
    Guid CreatorId,
    Guid OrganizationId,
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    EventType EventType,
    string? Description = null,
    string? Location = null,
    bool IsAllDay = false,
    List<Guid>? AttendeeIds = null,
    /// <summary>
    /// IANA timezone identifier (e.g. "America/New_York", "Europe/London").
    /// When null the event is stored as UTC.
    /// </summary>
    string? TimeZoneId = null,
    /// <summary>
    /// Optional recurrence rule for repeating events (L-6).
    /// </summary>
    RecurrenceRule? Recurrence = null
);
