using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record UserProfileUpdatedIntegrationEvent(
    Guid UserId,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    DateTime UpdatedAt) : DomainEvent;
