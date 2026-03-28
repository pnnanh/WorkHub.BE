using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Auth.Application.Commands.VerifyEmail;

internal sealed class VerifyEmailCommandHandler : ICommandHandler<VerifyEmailCommand, Result>
{
    private readonly IAuthUserLookupService _authUserLookupService;

    public VerifyEmailCommandHandler(IAuthUserLookupService authUserLookupService)
    {
        _authUserLookupService = authUserLookupService;
    }

    public async Task<Result> Handle(VerifyEmailCommand request, CancellationToken cancellationToken)
    {
        return await _authUserLookupService.VerifyEmailAsync(
            request.UserId,
            request.VerificationToken,
            cancellationToken);
    }
}
