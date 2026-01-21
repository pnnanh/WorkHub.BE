using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record ChecklistItemDeletedDomainEvent(
    Guid TaskId,
    Guid ChecklistItemId) : DomainEvent;
