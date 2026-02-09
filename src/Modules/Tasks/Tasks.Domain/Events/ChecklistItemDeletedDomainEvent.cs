using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskChecklistItemDeletedDomainEvent(
    Guid TaskId,
    Guid ChecklistItemId,
    Guid RequestingUserId) : DomainEvent;


