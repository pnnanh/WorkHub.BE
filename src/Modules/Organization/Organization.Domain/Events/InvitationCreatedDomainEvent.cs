using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Organization.Domain.Events;

public sealed record InvitationCreatedDomainEvent(
    Guid OrganizationId,
    Guid InvitationId,
    string Email,
    OrganizationMemberRole Role,
    Guid InvitedBy,
    DateTime ExpiresAt) : DomainEvent;
