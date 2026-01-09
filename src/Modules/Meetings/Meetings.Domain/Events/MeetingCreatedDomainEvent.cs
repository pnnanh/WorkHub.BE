using BuildingBlocks.Domain;

namespace Meetings.Domain.Events;

public sealed record MeetingCreatedDomainEvent(
    Guid MeetingId,
    Guid OrganizerId,
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    List<Guid> AttendeeIds) : DomainEvent;
