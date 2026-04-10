using Microsoft.EntityFrameworkCore;
using BuildingBlocks.Persistence;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;
using Users.Infrastructure.EF;

namespace Users.Infrastructure.Repositories;

public sealed class UserRepository : EfRepositoryBase<User, UsersDbContext>, IUserRepository
{
    public UserRepository(UsersDbContext context) : base(context) { }

    public async Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<List<User>> GetByIdsAsync(IReadOnlyList<UserId> ids, CancellationToken cancellationToken = default)
    {
        var rawIds = ids.Select(id => id.Value).ToList();
        return await _context.Users
            .Where(u => rawIds.Contains(u.Id.Value))
            .ToListAsync(cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Email.Value == email, cancellationToken);
    }

    public async Task<User?> GetByResetTokenAsync(string resetToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(resetToken))
            return null;

        return await _context.Users
            .FirstOrDefaultAsync(u => 
                u.ResetToken == resetToken && 
                u.ResetTokenExpiresAt.HasValue && 
                u.ResetTokenExpiresAt > DateTime.UtcNow, 
                cancellationToken);
    }

    public async Task<bool> ExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .AnyAsync(u => u.Email.Value == email, cancellationToken);
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
        => AddEntityAsync(user, cancellationToken);

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
        => UpdateEntityAsync(user);
}

