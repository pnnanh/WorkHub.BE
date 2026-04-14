using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;

namespace Auth.Application.Commands.ChangePassword;

internal sealed class ChangePasswordCommandHandler : ICommandHandler<ChangePasswordCommand, Result>
{
    private readonly IAuthUserLookupService _authUserLookupService;
    private readonly ITokenRevocationService _tokenRevocationService;

    public ChangePasswordCommandHandler(
        IAuthUserLookupService authUserLookupService,
        ITokenRevocationService tokenRevocationService)
    {
        _authUserLookupService = authUserLookupService;
        _tokenRevocationService = tokenRevocationService;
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

        return Result.Success();
    }
}
