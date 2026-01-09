using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Auth.Application.Commands.ChangePassword;

internal sealed class ChangePasswordCommandHandler : ICommandHandler<ChangePasswordCommand, Result>
{
    private readonly IUserRepository _userRepository;

    public ChangePasswordCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken);
        if (user is null)
        {
            return Result.Failure(
                Error.NotFound("Auth.UserNotFound", "User not found"));
        }

        var changeResult = user.ChangePassword(request.OldPassword, request.NewPassword);
        if (changeResult.IsFailure)
            return changeResult;

        await _userRepository.UpdateAsync(user, cancellationToken);

        return Result.Success();
    }
}
