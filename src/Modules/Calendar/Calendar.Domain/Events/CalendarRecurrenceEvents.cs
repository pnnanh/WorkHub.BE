using BuildingBlocks.Domain;

namespace Calendar.Domain.Events;

/// <summary>
/// Raised when a single occurrence of a recurring event is cancelled.
/// </summary>
public sealed record CalendarEventOccurrenceCancelledDomainEvent : DomainEvent
{
    public CalendarEventOccurrenceCancelledDomainEvent(
        Guid eventId,
        Guid creatorId,
        DateTime occurrenceStartUtc)
    {
        EventId = eventId;
        CreatorId = creatorId;
        OccurrenceStartUtc = occurrenceStartUtc;
    }

    public Guid CreatorId { get; init; }
    public DateTime OccurrenceStartUtc { get; init; }
}

/// <summary>
/// Raised when an entire recurring series is cancelled.
/// </summary>
public sealed record CalendarEventRecurrenceSeriesCancelledDomainEvent : DomainEvent
{
    public CalendarEventRecurrenceSeriesCancelledDomainEvent(
        Guid eventId,
        Guid creatorId)
    {
        EventId = eventId;
        CreatorId = creatorId;
    }

    public Guid CreatorId { get; init; }
}