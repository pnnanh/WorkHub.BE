using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Auth.Application.Commands.VerifyEmail;

internal sealed class VerifyEmailCommandHandler : ICommandHandler<VerifyEmailCommand, Result>
{
    private readonly IUserRepository _userRepository;

    public VerifyEmailCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result> Handle(VerifyEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken);
        if (user is null)
        {
            return Result.Failure(
                Error.NotFound("Auth.UserNotFound", "User not found"));
        }

        var verifyResult = user.VerifyEmail(request.VerificationToken);
        if (verifyResult.IsFailure)
            return verifyResult;

        await _userRepository.UpdateAsync(user, cancellationToken);

        return Result.Success();
    }
}
