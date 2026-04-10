using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Auth.Application.Queries.GetVerificationStatus;

internal sealed class GetVerificationStatusQueryHandler : IQueryHandler<GetVerificationStatusQuery, Result<VerificationStatusResponse>>
{
    private readonly IAuthUserLookupService _authUserLookupService;

    public GetVerificationStatusQueryHandler(IAuthUserLookupService authUserLookupService)
    {
        _authUserLookupService = authUserLookupService;
    }

    public async Task<Result<VerificationStatusResponse>> Handle(GetVerificationStatusQuery request, CancellationToken cancellationToken)
    {
        var status = await _authUserLookupService.GetVerificationStatusAsync(request.Email, cancellationToken);

        var response = new VerificationStatusResponse(
            status.UserExists,
            status.IsVerified,
            status.VerificationTokenExpiresAt);

        return Result<VerificationStatusResponse>.Success(response);
    }
}
