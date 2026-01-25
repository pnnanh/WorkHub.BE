using BuildingBlocks.Domain;

namespace Users.Domain.Events;

public record UserSuspendedDomainEvent(
    Guid UserId,
    string? Reason,
    DateTime SuspendedAt
) : DomainEvent;
