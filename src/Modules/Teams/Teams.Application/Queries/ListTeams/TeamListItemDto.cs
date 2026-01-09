using SharedKernel.Domain.Enums;

namespace Teams.Application.Queries.ListTeams;

public sealed record TeamListItemDto(
    Guid Id,
    Guid OrganizationId,
    string Name,
    Guid LeadId,
    string LeadName,
    TeamStatus Status,
    int MemberCount,
    DateTime CreatedAt);
