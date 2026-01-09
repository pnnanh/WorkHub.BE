using BuildingBlocks.Domain;

namespace Organization.Domain.Events;

public sealed record OrganizationUpdatedDomainEvent(
    Guid OrganizationId,
    string Name) : DomainEvent;
