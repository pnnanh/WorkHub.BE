using BuildingBlocks.Domain;

namespace Auth.Domain.Events;

public record PasswordResetRequestedDomainEvent(
    Guid UserId,
    string Email,
    string ResetToken,
    DateTime RequestedAt,
    DateTime ExpiresAt
) : DomainEvent;
