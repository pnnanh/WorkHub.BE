using SharedKernel.Domain.Enums;

namespace Teams.Application.Queries.GetTeamDetails;

public sealed record TeamDetailsDto(
    Guid Id,
    Guid OrganizationId,
    string Name,
    string? Description,
    Guid LeadId,
    string LeadName,
    TeamStatus Status,
    int MemberCount,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
