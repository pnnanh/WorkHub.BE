using BuildingBlocks.Domain;

namespace Auth.Domain.Events;

public record PasswordChangedDomainEvent(
    Guid UserId,
    DateTime ChangedAt
) : DomainEvent;
