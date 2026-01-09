using SharedKernel.Domain.Enums;

namespace Organization.Application.Queries.ListOrganizations;

public sealed record OrganizationListItemDto(
    Guid Id,
    string Name,
    string? Industry,
    string? LogoUrl,
    OrganizationStatus Status,
    int MemberCount,
    DateTime CreatedAt);
