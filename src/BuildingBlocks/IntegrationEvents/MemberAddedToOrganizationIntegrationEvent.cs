using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record MemberAddedToOrganizationIntegrationEvent(
    Guid OrganizationId,
    Guid UserId,
    string Role) : DomainEvent;
