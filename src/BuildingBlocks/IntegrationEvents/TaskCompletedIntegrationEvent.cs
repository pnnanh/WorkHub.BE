using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record TaskCompletedIntegrationEvent(
    Guid TaskId,
    Guid CompletedById,
    DateTime CompletedAt) : DomainEvent;
