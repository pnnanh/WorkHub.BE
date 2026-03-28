using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record OrganizationCreatedIntegrationEvent(
    Guid OrganizationId,
    string Name,
    Guid CreatorId) : DomainEvent;
