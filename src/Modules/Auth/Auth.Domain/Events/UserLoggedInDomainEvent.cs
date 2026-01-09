using BuildingBlocks.Domain;

namespace Auth.Domain.Events;

public record UserLoggedInDomainEvent(
    Guid UserId,
    string Email,
    string IpAddress,
    DateTime LoginAt
) : DomainEvent;
