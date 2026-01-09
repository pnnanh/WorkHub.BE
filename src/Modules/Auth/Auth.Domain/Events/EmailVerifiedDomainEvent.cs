using BuildingBlocks.Domain;

namespace Auth.Domain.Events;

public record EmailVerifiedDomainEvent(
    Guid UserId,
    string Email,
    DateTime VerifiedAt
) : DomainEvent;
