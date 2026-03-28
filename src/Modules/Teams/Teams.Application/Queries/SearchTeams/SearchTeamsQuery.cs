using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Teams.Application.Queries.SearchTeams;

public sealed record SearchTeamsQuery(
    Guid OrganizationId,
    string? SearchTerm,
    int PageNumber,
    int PageSize) : IQuery<Result<SearchTeamsResult>>;

public sealed record SearchTeamsResult(
    List<TeamSearchDto> Teams,
    int TotalCount,
    int PageNumber,
    int PageSize
);

public sealed record TeamSearchDto(
    Guid Id,
    string Name,
    string? Description,
    Guid LeadId,
    string? LeadName,
    int MemberCount,
    DateTime CreatedAt
);
