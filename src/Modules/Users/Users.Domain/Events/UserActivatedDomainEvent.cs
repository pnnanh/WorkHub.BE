using BuildingBlocks.Domain;

namespace Users.Domain.Events;

public record UserActivatedDomainEvent(
    Guid UserId,
    DateTime ActivatedAt
) : DomainEvent;
