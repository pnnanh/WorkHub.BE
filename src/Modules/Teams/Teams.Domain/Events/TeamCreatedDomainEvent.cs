using BuildingBlocks.Domain;

namespace Teams.Domain.Events;

public sealed record TeamCreatedDomainEvent(
    Guid TeamId,
    Guid OrganizationId,
    string Name,
    Guid LeadId) : DomainEvent;
