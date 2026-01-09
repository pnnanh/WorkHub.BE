using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Organization.Domain.Events;

public sealed record MemberAddedDomainEvent(
    Guid OrganizationId,
    Guid UserId,
    OrganizationMemberRole Role) : DomainEvent;
