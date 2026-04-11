namespace SharedKernel.Application;

/// <summary>
/// Abstraction for revoking already-issued access tokens.
/// </summary>
public interface ITokenRevocationService
{
    Task RevokeAsync(string token, CancellationToken cancellationToken = default);
}