namespace Auth.Application.Services;

public interface IJwtTokenGenerator
{
    string Generate(Guid userId, string email, string firstName, string lastName, IEnumerable<string>? roles = null);
}
