using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record FileDeletedIntegrationEvent(
    Guid FileMetadataId,
    Guid DeletedBy,
    DateTime DeletedAtUtc) : DomainEvent;
