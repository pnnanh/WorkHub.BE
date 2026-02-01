using BuildingBlocks.Pagination;
using Microsoft.EntityFrameworkCore;
using Users.Application.Queries.ListUsers;
using Users.Application.ReadStores;
using Users.Infrastructure.EF;

namespace Users.Infrastructure.ReadStores;

public sealed class UsersReadStore : IUsersReadStore
{
    private readonly UsersDbContext _context;

    public UsersReadStore(UsersDbContext context)
    {
        _context = context;
    }

    public async Task<PagedList<UserListItemDto>> GetUsersAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        string? statusFilter,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Users.AsQueryable();

        // Apply search filter
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(u =>
                u.FirstName.Contains(searchTerm) ||
                u.LastName.Contains(searchTerm) ||
                u.Email.Value.Contains(searchTerm));
        }

        // Apply status filter
        if (!string.IsNullOrWhiteSpace(statusFilter))
        {
            query = query.Where(u => u.Status.ToString() == statusFilter);
        }

        // Get total count
        var totalCount = await query.CountAsync(cancellationToken);

        // Apply pagination
        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserListItemDto(
                u.Id.Value,
                u.Email.Value,
                u.FirstName,
                u.LastName,
                u.Status.ToString(),
                u.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedList<UserListItemDto>(
            users,
            pageNumber,
            pageSize,
            totalCount);
    }
}
