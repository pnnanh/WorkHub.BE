using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Organization.Domain.Events;

public sealed record MemberRoleUpdatedDomainEvent(
    Guid OrganizationId,
    Guid UserId,
    OrganizationMemberRole NewRole) : DomainEvent;
