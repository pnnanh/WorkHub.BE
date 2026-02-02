using BuildingBlocks.Domain;

namespace Users.Domain.Events;

public record PasswordResetCompletedDomainEvent(
    Guid UserId,
    string Email,
    DateTime ResetAt
) : DomainEvent;
