using BuildingBlocks.Domain;

namespace Auth.Domain.Events;

public record PasswordResetDomainEvent(
    Guid UserId,
    DateTime ResetAt
) : DomainEvent;
