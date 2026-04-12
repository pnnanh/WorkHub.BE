using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record OrganizationArchivedIntegrationEvent(Guid OrganizationId) : DomainEvent;