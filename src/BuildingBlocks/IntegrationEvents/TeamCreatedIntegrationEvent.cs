using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record TeamCreatedIntegrationEvent(
    Guid TeamId,
    Guid OrganizationId,
    string Name,
    Guid LeadId) : DomainEvent;
