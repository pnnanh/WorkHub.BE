using BuildingBlocks.Domain;

namespace Users.Domain.Events;

public record PasswordResetTokenGeneratedDomainEvent(
    Guid UserId,
    string Email,
    string ResetToken,
    DateTime ExpiresAt
) : DomainEvent;
