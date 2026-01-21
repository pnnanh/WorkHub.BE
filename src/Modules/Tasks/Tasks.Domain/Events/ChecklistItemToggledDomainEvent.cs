using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record ChecklistItemToggledDomainEvent(
    Guid TaskId,
    Guid ChecklistItemId,
    bool IsCompleted,
    Guid UserId) : DomainEvent;
