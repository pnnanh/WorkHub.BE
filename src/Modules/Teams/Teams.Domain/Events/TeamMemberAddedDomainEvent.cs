using BuildingBlocks.Domain;

namespace Teams.Domain.Events;

public sealed record TeamMemberAddedDomainEvent(
    Guid TeamId,
    Guid UserId) : DomainEvent;
