using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Auth.Application.Commands.ChangePassword;

internal sealed class ChangePasswordCommandHandler : ICommandHandler<ChangePasswordCommand, Result>
{
    private readonly IAuthUserLookupService _authUserLookupService;
    private readonly ITokenRevocationService _tokenRevocationService;
    private readonly ISessionTerminator _sessionTerminator;

    public ChangePasswordCommandHandler(
        IAuthUserLookupService authUserLookupService,
        ITokenRevocationService tokenRevocationService,
        ISessionTerminator sessionTerminator)
    {
        _authUserLookupService = authUserLookupService;
        _tokenRevocationService = tokenRevocationService;
        _sessionTerminator = sessionTerminator;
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

        await _tokenRevocationService.RevokeAllUserSessionsAsync(request.UserId, cancellationToken);
    await _sessionTerminator.TerminateUserSessionsAsync(request.UserId, "Password changed", cancellationToken);

        return Result.Success();
    }
}
