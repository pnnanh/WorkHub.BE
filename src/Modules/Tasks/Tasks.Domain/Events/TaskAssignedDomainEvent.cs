using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskAssignedDomainEvent(
    Guid TaskId,
    Guid AssigneeId,
    Guid AssignedById) : DomainEvent;
