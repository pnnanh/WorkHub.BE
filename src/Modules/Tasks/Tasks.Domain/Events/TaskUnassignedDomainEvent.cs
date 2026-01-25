using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskUnassignedDomainEvent(
    Guid TaskId,
    Guid PreviousAssigneeId) : DomainEvent;
