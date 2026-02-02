using Microsoft.EntityFrameworkCore;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;
using Users.Infrastructure.EF;

namespace Users.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly UsersDbContext _context;

    public UserRepository(UsersDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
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

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await _context.Users.AddAsync(user, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync(cancellationToken);
    }
}

