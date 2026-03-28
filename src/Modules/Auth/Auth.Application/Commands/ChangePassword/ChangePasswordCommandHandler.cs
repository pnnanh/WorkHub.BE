using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Auth.Application.Commands.ChangePassword;

internal sealed class ChangePasswordCommandHandler : ICommandHandler<ChangePasswordCommand, Result>
{
    private readonly IAuthUserLookupService _authUserLookupService;

    public ChangePasswordCommandHandler(IAuthUserLookupService authUserLookupService)
    {
        _authUserLookupService = authUserLookupService;
    }

    public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        return await _authUserLookupService.ChangePasswordAsync(
            request.UserId,
            request.OldPassword,
            request.NewPassword,
            cancellationToken);
    }
}
