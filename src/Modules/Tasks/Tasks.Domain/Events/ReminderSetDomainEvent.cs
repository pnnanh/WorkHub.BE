using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record ReminderSetDomainEvent(
    Guid TaskId,
    DateTime ReminderAt) : DomainEvent;
