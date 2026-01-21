using BuildingBlocks.Domain;

namespace Meetings.Domain.Events;

public sealed record MeetingUpdatedDomainEvent(
    Guid MeetingId,
    string Title,
    DateTime StartTime,
    DateTime EndTime) : DomainEvent;

public sealed record MeetingRescheduledDomainEvent(
    Guid MeetingId,
    DateTime NewStartTime,
    DateTime NewEndTime,
    List<Guid> AttendeeIds) : DomainEvent;

public sealed record MeetingStartedDomainEvent(
    Guid MeetingId,
    DateTime StartedAt) : DomainEvent;

public sealed record MeetingEndedDomainEvent(
    Guid MeetingId,
    DateTime EndedAt) : DomainEvent;

public sealed record MeetingCancelledDomainEvent(
    Guid MeetingId,
    List<Guid> AttendeeIds) : DomainEvent;

public sealed record AttendeeAddedDomainEvent(
    Guid MeetingId,
    Guid UserId,
    bool IsRequired) : DomainEvent;

public sealed record AttendeeRemovedDomainEvent(
    Guid MeetingId,
    Guid UserId) : DomainEvent;

public sealed record AgendaItemAddedDomainEvent(
    Guid MeetingId,
    string Title) : DomainEvent;

public sealed record AgendaItemUpdatedDomainEvent(
    Guid MeetingId,
    Guid AgendaItemId,
    string Title) : DomainEvent;

public sealed record AgendaItemDeletedDomainEvent(
    Guid MeetingId,
    Guid AgendaItemId) : DomainEvent;

public sealed record MinutesAddedDomainEvent(
    Guid MeetingId,
    string Content,
    int ActionItemsCount) : DomainEvent;

public sealed record MinutesUpdatedDomainEvent(
    Guid MeetingId,
    string Content) : DomainEvent;
