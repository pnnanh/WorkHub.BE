using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record UserDeactivatedIntegrationEvent(
    Guid UserId,
    string Reason,
    DateTime DeactivatedAt) : DomainEvent;