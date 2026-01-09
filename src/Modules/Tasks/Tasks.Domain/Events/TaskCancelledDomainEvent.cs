using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskCancelledDomainEvent(
    Guid TaskId,
    Guid CancelledById) : DomainEvent;
