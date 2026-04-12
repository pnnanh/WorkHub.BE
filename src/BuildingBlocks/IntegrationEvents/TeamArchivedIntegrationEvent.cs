using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record TeamArchivedIntegrationEvent(Guid TeamId) : DomainEvent;