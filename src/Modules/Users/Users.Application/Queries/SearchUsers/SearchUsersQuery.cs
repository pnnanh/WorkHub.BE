using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Queries.SearchUsers;

public sealed record SearchUsersQuery(
    string? SearchTerm,
    Guid? OrganizationId,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<Result<SearchUsersResponse>>;

public sealed record SearchUsersResponse(
    List<UserSearchResultDto> Users,
    int TotalCount,
    int PageNumber,
    int PageSize
);

public sealed record UserSearchResultDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? AvatarUrl,
    Guid? CurrentOrganizationId
);
