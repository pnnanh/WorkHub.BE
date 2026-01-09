using BuildingBlocks.Domain;

namespace Auth.Domain.Events;

public record TokenRefreshedDomainEvent(
    Guid UserId,
    Guid OldTokenId,
    Guid NewTokenId,
    DateTime RefreshedAt
) : DomainEvent;
