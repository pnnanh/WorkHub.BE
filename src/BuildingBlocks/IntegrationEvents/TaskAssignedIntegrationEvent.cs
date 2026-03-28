using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record TaskAssignedIntegrationEvent(
    Guid TaskId,
    Guid AssigneeId,
    Guid AssignedById) : DomainEvent;
