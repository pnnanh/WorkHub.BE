using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Auth.Application.Commands.ResendVerification;

internal sealed class ResendVerificationCommandHandler : ICommandHandler<ResendVerificationCommand, Result>
{
    private readonly IAuthUserLookupService _authUserLookupService;

    public ResendVerificationCommandHandler(IAuthUserLookupService authUserLookupService)
    {
        _authUserLookupService = authUserLookupService;
    }

    public async Task<Result> Handle(ResendVerificationCommand request, CancellationToken cancellationToken)
    {
        return await _authUserLookupService.ResendVerificationAsync(request.Email, cancellationToken);
    }
}
