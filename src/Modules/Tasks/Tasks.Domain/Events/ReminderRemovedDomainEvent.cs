using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record ReminderRemovedDomainEvent(
    Guid TaskId) : DomainEvent;
