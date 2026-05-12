using SharedKernel.Domain.Enums;

namespace Organization.API.Requests;

public sealed record UpdateOrganizationMemberRoleRequest(
    OrganizationMemberRole Role);
