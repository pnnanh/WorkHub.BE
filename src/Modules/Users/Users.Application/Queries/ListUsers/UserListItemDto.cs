using BuildingBlocks.Pagination;
using BuildingBlocks.Cqrs;

namespace Users.Application.Queries.ListUsers;

public record UserListItemDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string Status,
    DateTime CreatedAt
);

public record ListUsersQuery(
    int PageNumber,
    int PageSize,
    string? SearchTerm = null,
    string? StatusFilter = null
) : IQuery<PagedList<UserListItemDto>>;
