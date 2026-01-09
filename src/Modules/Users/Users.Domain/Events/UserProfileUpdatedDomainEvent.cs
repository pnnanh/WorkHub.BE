using BuildingBlocks.Domain;

namespace Users.Domain.Events;

public record UserProfileUpdatedDomainEvent(
    Guid UserId,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    DateTime UpdatedAt
) : DomainEvent;
