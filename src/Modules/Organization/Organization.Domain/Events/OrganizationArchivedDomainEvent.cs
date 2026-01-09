using BuildingBlocks.Domain;

namespace Organization.Domain.Events;

public sealed record OrganizationArchivedDomainEvent(Guid OrganizationId) : DomainEvent;
