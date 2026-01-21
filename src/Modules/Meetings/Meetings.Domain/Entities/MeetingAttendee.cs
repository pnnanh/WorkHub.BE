using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Meetings.Domain.Entities;

public sealed class MeetingAttendee : Entity<Guid>
{
    public Guid MeetingId { get; private set; }
    public Guid UserId { get; private set; }
    public bool IsRequired { get; private set; }
    public AttendeeResponseStatus ResponseStatus { get; private set; }
    public DateTime? RespondedAt { get; private set; }
    public DateTime? JoinedAt { get; private set; }
    public DateTime? LeftAt { get; private set; }

    private MeetingAttendee() { } // EF Core

    internal MeetingAttendee(
        Guid id,
        Guid meetingId,
        Guid userId,
        bool isRequired) : base(id)
    {
        MeetingId = meetingId;
        UserId = userId;
        IsRequired = isRequired;
        ResponseStatus = AttendeeResponseStatus.Pending;
    }

    internal void UpdateResponse(AttendeeResponseStatus status)
    {
        ResponseStatus = status;
        RespondedAt = DateTime.UtcNow;
    }

    internal void MarkJoined()
    {
        JoinedAt = DateTime.UtcNow;
    }

    internal void MarkLeft()
    {
        LeftAt = DateTime.UtcNow;
    }
}
