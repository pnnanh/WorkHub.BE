using SharedKernel.Domain.Enums;

namespace Organization.API.Requests;

public sealed record AddOrganizationMemberRequest(
    Guid UserId,
    OrganizationMemberRole Role);
