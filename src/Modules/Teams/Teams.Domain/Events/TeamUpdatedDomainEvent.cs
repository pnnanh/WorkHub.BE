using BuildingBlocks.Domain;

namespace Teams.Domain.Events;

public sealed record TeamUpdatedDomainEvent(
    Guid TeamId,
    string Name) : DomainEvent;
