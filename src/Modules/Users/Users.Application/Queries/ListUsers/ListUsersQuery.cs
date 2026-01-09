using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using WorkHub.Users.Application.Queries.ListUsers;

namespace WorkHub.Users.Application.Queries.ListUsers;

public record ListUsersQuery : IQuery<PagedList<UserListItemDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SearchTerm { get; init; }
    public string? Status { get; init; }
}

public record UserListItemDto(Guid Id, string Email, string FirstName, string LastName, string Status);
