using BuildingBlocks.Domain;

namespace Auth.Domain.Aggregates;

public readonly record struct LoginAttemptId(Guid Value)
{
    public static LoginAttemptId New() => new(Guid.NewGuid());
}

public sealed class LoginAttempt : Entity<LoginAttemptId>
{
    public string Email { get; private set; } = string.Empty;
    public bool IsSuccessful { get; private set; }
    public DateTime AttemptedAt { get; private set; }

    private LoginAttempt()
    {
    }

    private LoginAttempt(LoginAttemptId id, string email, bool isSuccessful, DateTime attemptedAt)
        : base(id)
    {
        Email = email;
        IsSuccessful = isSuccessful;
        AttemptedAt = attemptedAt;
        CreatedAt = attemptedAt;
    }

    public static LoginAttempt Create(string email, bool isSuccessful, DateTime attemptedAt)
    {
        return new LoginAttempt(LoginAttemptId.New(), email.Trim(), isSuccessful, attemptedAt);
    }
}