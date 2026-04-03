using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Microsoft.Extensions.Logging;

namespace Auth.Application.Commands.ForgotPassword;

internal sealed class ForgotPasswordCommandHandler : ICommandHandler<ForgotPasswordCommand, Result>
{
    private readonly IAuthUserLookupService _authUserLookupService;
    private readonly ILogger<ForgotPasswordCommandHandler> _logger;

    public ForgotPasswordCommandHandler(
        IAuthUserLookupService authUserLookupService,
        ILogger<ForgotPasswordCommandHandler> logger)
    {
        _authUserLookupService = authUserLookupService;
        _logger = logger;
    }

    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        var outcome = await _authUserLookupService.GeneratePasswordResetTokenAsync(request.Email, cancellationToken);

        if (!outcome.UserExists)
        {
            _logger.LogInformation("Password reset requested for non-existent email: {Email}", request.Email);
            return Result.Success();
        }

        if (!outcome.TokenGenerated)
        {
            _logger.LogWarning("Failed to generate reset token for user {UserId}", outcome.UserId);
            return Result.Failure(
                Error.Internal(
                    ErrorCodes.AuthPasswordResetTokenGenerationFailed,
                    "Unable to process password reset request"));
        }

        _logger.LogInformation("Password reset token generated for {Email}", request.Email);

        return Result.Success();
    }
}

