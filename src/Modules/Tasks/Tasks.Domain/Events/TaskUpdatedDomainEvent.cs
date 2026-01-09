using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskUpdatedDomainEvent(
    Guid TaskId,
    string Title) : DomainEvent;
