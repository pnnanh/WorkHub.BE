using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskChecklistItemAddedDomainEvent(
    Guid TaskId,
    Guid ChecklistItemId,
    string Description,
    Guid RequestingUserId) : DomainEvent;




