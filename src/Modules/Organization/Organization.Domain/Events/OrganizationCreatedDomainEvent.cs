using BuildingBlocks.Domain;

namespace Organization.Domain.Events;

public sealed record OrganizationCreatedDomainEvent(
    Guid OrganizationId,
    string Name,
    Guid CreatorId) : DomainEvent;
