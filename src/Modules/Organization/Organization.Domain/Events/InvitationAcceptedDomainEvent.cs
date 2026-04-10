using BuildingBlocks.Domain;

namespace Organization.Domain.Events;

public sealed record InvitationAcceptedDomainEvent(
    Guid OrganizationId,
    Guid InvitationId,
    string Email) : DomainEvent;
