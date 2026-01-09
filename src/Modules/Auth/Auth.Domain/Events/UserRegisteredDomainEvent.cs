using BuildingBlocks.Domain;

namespace Auth.Domain.Events;

public record UserRegisteredDomainEvent(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string VerificationToken
) : DomainEvent;
