using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Auth.Application.Commands.Register;

internal sealed class RegisterCommandHandler : ICommandHandler<RegisterCommand, Result<Guid>>
{
    private readonly IAuthUserLookupService _authUserLookupService;

    public RegisterCommandHandler(IAuthUserLookupService authUserLookupService)
    {
        _authUserLookupService = authUserLookupService;
    }

    public async Task<Result<Guid>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        return await _authUserLookupService.RegisterAsync(
            request.Email,
            request.FirstName,
            request.LastName,
            request.Password,
            request.PhoneNumber,
            cancellationToken);
    }
}
