using BuildingBlocks.Domain;

namespace Users.Domain.Events;

public record UserRegisteredDomainEvent(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string VerificationToken
) : DomainEvent;
