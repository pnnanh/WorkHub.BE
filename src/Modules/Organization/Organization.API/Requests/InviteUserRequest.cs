using SharedKernel.Domain.Enums;

namespace Organization.API.Requests;

public sealed record InviteUserRequest(
    string Email,
    OrganizationMemberRole Role);
