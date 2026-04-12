using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record MemberRemovedFromOrganizationIntegrationEvent(
    Guid OrganizationId,
    Guid UserId) : DomainEvent;