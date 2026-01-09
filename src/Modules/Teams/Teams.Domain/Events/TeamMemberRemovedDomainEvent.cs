using BuildingBlocks.Domain;

namespace Teams.Domain.Events;

public sealed record TeamMemberRemovedDomainEvent(
    Guid TeamId,
    Guid UserId) : DomainEvent;
