using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Microsoft.Extensions.Logging;

namespace Auth.Application.Commands.ResetPassword;

internal sealed class ResetPasswordCommandHandler : ICommandHandler<ResetPasswordCommand, Result>
{
    private readonly IAuthUserLookupService _authUserLookupService;
    private readonly ILogger<ResetPasswordCommandHandler> _logger;

    public ResetPasswordCommandHandler(
        IAuthUserLookupService authUserLookupService,
        ILogger<ResetPasswordCommandHandler> logger)
    {
        _authUserLookupService = authUserLookupService;
        _logger = logger;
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

        _logger.LogInformation("Password successfully reset");

        return Result.Success();
    }
}

