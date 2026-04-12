using Auth.Domain.Aggregates;

namespace Auth.Domain.Repositories;

public interface ILoginAttemptRepository
{
    Task<int> CountFailedAttemptsSinceAsync(string email, DateTime sinceUtc, CancellationToken cancellationToken = default);
    Task AddAsync(LoginAttempt loginAttempt, CancellationToken cancellationToken = default);
}