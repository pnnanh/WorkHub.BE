using BuildingBlocks.Domain;

namespace Teams.Domain.Events;

public sealed record TeamUnarchivedDomainEvent(Guid TeamId) : DomainEvent;
