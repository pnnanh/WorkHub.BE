using SharedKernel.Domain.Enums;

namespace Organization.Application.Queries.GetOrganizationDetails;

public sealed record OrganizationDetailsDto(
    Guid Id,
    string Name,
    string? Description,
    string? Industry,
    string? LogoUrl,
    OrganizationStatus Status,
    int MemberCount,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
