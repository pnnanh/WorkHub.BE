using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskChecklistItemToggledDomainEvent(
    Guid TaskId,
    Guid ChecklistItemId,
    bool IsCompleted,
    Guid RequestingUserId) : DomainEvent;


