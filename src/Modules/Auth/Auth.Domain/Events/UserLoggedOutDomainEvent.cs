using BuildingBlocks.Domain;

namespace Auth.Domain.Events;

public record UserLoggedOutDomainEvent(
    Guid UserId,
    Guid RefreshTokenId,
    DateTime LoggedOutAt
) : DomainEvent;
