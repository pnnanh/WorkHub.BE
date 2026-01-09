using BuildingBlocks.Domain;

namespace Users.Domain.Events;

public record UserDeactivatedDomainEvent(
    Guid UserId,
    string Reason,
    DateTime DeactivatedAt
) : DomainEvent;
