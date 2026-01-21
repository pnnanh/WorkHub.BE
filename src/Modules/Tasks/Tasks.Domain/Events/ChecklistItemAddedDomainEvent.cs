using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record ChecklistItemAddedDomainEvent(
    Guid TaskId,
    Guid ChecklistItemId,
    string Description) : DomainEvent;
