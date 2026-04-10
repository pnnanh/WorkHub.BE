using BuildingBlocks.Domain;

namespace Organization.Domain.Events;

public sealed record InvitationDeclinedDomainEvent(
    Guid OrganizationId,
    Guid InvitationId,
    string Email) : DomainEvent;
