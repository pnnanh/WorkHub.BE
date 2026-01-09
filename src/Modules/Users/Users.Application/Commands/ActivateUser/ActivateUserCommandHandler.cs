using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Commands.ActivateUser;

internal sealed class ActivateUserCommandHandler : ICommandHandler<ActivateUserCommand, Result>
{
    private readonly IUserRepository _userRepository;

    public ActivateUserCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result> Handle(ActivateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken);
        if (user is null)
        {
            return Result.Failure(
                Error.NotFound("User.NotFound", "User not found"));
        }

        var activateResult = user.Activate();
        if (activateResult.IsFailure)
            return activateResult;

        await _userRepository.UpdateAsync(user, cancellationToken);

        return Result.Success();
    }
}
