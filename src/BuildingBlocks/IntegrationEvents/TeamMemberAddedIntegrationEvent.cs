using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record TeamMemberAddedIntegrationEvent(
    Guid TeamId,
    Guid UserId) : DomainEvent;
