using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record TeamMemberRemovedIntegrationEvent(
    Guid TeamId,
    Guid UserId) : DomainEvent;