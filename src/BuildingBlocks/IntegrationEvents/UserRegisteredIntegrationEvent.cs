using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record UserRegisteredIntegrationEvent(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName) : DomainEvent;
