using SharedKernel.Domain.Enums;

namespace Organization.Application.Queries.ListMembers;

public sealed record OrganizationMemberDto(
    Guid UserId,
    string UserName,
    string Email,
    OrganizationMemberRole Role,
    DateTime JoinedAt);
