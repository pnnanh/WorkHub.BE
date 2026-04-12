using Auth.Domain.Aggregates;
using Auth.Domain.Repositories;
using Auth.Infrastructure.EF;
using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Auth.Infrastructure.Repositories;

public sealed class LoginAttemptRepository : EfRepositoryBase<LoginAttempt, AuthDbContext>, ILoginAttemptRepository
{
    public LoginAttemptRepository(AuthDbContext context)
        : base(context)
    {
    }

    public Task<int> CountFailedAttemptsSinceAsync(string email, DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        return _context.Set<LoginAttempt>()
            .CountAsync(
                loginAttempt => loginAttempt.Email == email &&
                                !loginAttempt.IsSuccessful &&
                                loginAttempt.AttemptedAt >= sinceUtc,
                cancellationToken);
    }

    public Task AddAsync(LoginAttempt loginAttempt, CancellationToken cancellationToken = default)
        => AddEntityAsync(loginAttempt, cancellationToken);
}