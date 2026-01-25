using BuildingBlocks.Domain;

namespace Organization.Domain.Events;

public sealed record InvitationResentDomainEvent(
    Guid OrganizationId,
    Guid InvitationId) : DomainEvent;
