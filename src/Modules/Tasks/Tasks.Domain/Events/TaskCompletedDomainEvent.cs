using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskCompletedDomainEvent(
    Guid TaskId,
    Guid CompletedById,
    DateTime CompletedAt) : DomainEvent;
