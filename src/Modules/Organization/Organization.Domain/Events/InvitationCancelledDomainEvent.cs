using BuildingBlocks.Domain;

namespace Organization.Domain.Events;

public sealed record InvitationCancelledDomainEvent(
    Guid OrganizationId,
    Guid InvitationId) : DomainEvent;
