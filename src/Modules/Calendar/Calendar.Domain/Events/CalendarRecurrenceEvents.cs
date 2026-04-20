using BuildingBlocks.Domain;

namespace Calendar.Domain.Events;

/// <summary>
/// Raised when a single occurrence of a recurring event is cancelled.
/// </summary>
public sealed record CalendarEventOccurrenceCancelledDomainEvent(
    Guid EventId,
    Guid CreatorId,
    DateTime OccurrenceStartUtc) : DomainEvent;

/// <summary>
/// Raised when an entire recurring series is cancelled.
/// </summary>
public sealed record CalendarEventRecurrenceSeriesCancelledDomainEvent(
    Guid EventId,
    Guid CreatorId) : DomainEvent;
