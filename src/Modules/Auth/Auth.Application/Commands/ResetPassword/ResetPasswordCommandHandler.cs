using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Microsoft.Extensions.Logging;
using SharedKernel.Application;

namespace Auth.Application.Commands.ResetPassword;

internal sealed class ResetPasswordCommandHandler : ICommandHandler<ResetPasswordCommand, Result>
{
    private readonly IAuthUserLookupService _authUserLookupService;
    private readonly ILogger<ResetPasswordCommandHandler> _logger;
    private readonly ITokenRevocationService _tokenRevocationService;

    public ResetPasswordCommandHandler(
        IAuthUserLookupService authUserLookupService,
        ILogger<ResetPasswordCommandHandler> logger,
        ITokenRevocationService tokenRevocationService)
    {
        _authUserLookupService = authUserLookupService;
        _logger = logger;
        _tokenRevocationService = tokenRevocationService;
    }

    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var resetResult = await _authUserLookupService.ResetPasswordAsync(
            request.ResetToken,
            request.NewPassword,
            cancellationToken);

        if (resetResult.IsFailure)
        {
            _logger.LogWarning("Password reset failed: {Error}", resetResult.Error.Message);
            return resetResult;
        }

        await _tokenRevocationService.RevokeAllUserSessionsAsync(resetResult.Value, cancellationToken);

        _logger.LogInformation("Password successfully reset for user {UserId}", resetResult.Value);

        return Result.Success();
    }
}

