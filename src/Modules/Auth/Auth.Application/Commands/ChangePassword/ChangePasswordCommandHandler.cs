using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Microsoft.Extensions.Logging;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Auth.Application.Commands.ChangePassword;

internal sealed class ChangePasswordCommandHandler : ICommandHandler<ChangePasswordCommand, Result>
{
    private readonly IAuthUserLookupService _authUserLookupService;
    private readonly ITokenRevocationService _tokenRevocationService;
    private readonly ISessionTerminator _sessionTerminator;
    private readonly ILogger<ChangePasswordCommandHandler> _logger;

    public ChangePasswordCommandHandler(
        IAuthUserLookupService authUserLookupService,
        ITokenRevocationService tokenRevocationService,
        ISessionTerminator sessionTerminator,
        ILogger<ChangePasswordCommandHandler> logger)
    {
        _authUserLookupService = authUserLookupService;
        _tokenRevocationService = tokenRevocationService;
        _sessionTerminator = sessionTerminator;
        _logger = logger;
    }

    public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var result = await _authUserLookupService.ChangePasswordAsync(
            request.UserId,
            request.OldPassword,
            request.NewPassword,
            cancellationToken);

        if (result.IsFailure)
            return result;

        // Password change is committed. Best-effort revocation: failure is logged but does not
        // roll back the password change (which would require a second credential interaction).
        // Existing sessions will expire naturally within their configured JWT lifetime.
        try
        {
            await _tokenRevocationService.RevokeAllUserSessionsAsync(request.UserId, cancellationToken);
            await _sessionTerminator.TerminateUserSessionsAsync(request.UserId, "Password changed", cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Session revocation failed after password change for user {UserId}. " +
                "Existing tokens remain valid until expiry.",
                request.UserId);

            return Result.Failure(Error.Validation(
                ErrorCodes.AuthSessionInvalidated,
                "Password changed successfully, but active sessions could not be terminated. Please sign out from all devices manually."));
        }

        return Result.Success();
    }
}
