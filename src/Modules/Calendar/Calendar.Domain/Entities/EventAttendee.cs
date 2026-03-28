using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Calendar.Domain.Entities;

public sealed class EventAttendee : Entity<Guid>
{
    public Guid CalendarEventId { get; private set; }
    public Guid UserId { get; private set; }
    public AttendeeResponseStatus ResponseStatus { get; private set; }
    public DateTime AddedAt { get; private set; }
    public DateTime? RespondedAt { get; private set; }

    private EventAttendee() { } // EF Core

    internal EventAttendee(
        Guid id,
        Guid calendarEventId,
        Guid userId,
        DateTime addedAt) : base(id)
    {
        CalendarEventId = calendarEventId;
        UserId = userId;
        ResponseStatus = AttendeeResponseStatus.Pending;
        AddedAt = addedAt;
    }

    internal void UpdateResponse(AttendeeResponseStatus status, DateTime utcNow)
    {
        ResponseStatus = status;
        RespondedAt = utcNow;
    }
}
