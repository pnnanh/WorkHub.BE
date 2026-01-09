using SharedKernel.Domain.Enums;

namespace Teams.Application.Queries.GetTeamMembers;

public sealed record TeamMemberDto(
    Guid UserId,
    string UserName,
    string Email,
    TeamMemberRole Role,
    DateTime JoinedAt);
