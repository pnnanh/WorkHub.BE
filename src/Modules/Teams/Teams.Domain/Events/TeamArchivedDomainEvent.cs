using BuildingBlocks.Domain;

namespace Teams.Domain.Events;

public sealed record TeamArchivedDomainEvent(Guid TeamId) : DomainEvent;
