using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Commands.DeactivateUser;

internal sealed class DeactivateUserCommandHandler : ICommandHandler<DeactivateUserCommand, Result>
{
    private readonly IUserRepository _userRepository;

    public DeactivateUserCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result> Handle(DeactivateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken);
        if (user is null)
        {
            return Result.Failure(
                Error.NotFound("User.NotFound", "User not found"));
        }

        var deactivateResult = user.Deactivate(request.Reason);
        if (deactivateResult.IsFailure)
            return deactivateResult;

        await _userRepository.UpdateAsync(user, cancellationToken);

        return Result.Success();
    }
}
