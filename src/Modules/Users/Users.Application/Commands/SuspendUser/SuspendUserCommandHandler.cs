using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Commands.SuspendUser;

internal sealed class SuspendUserCommandHandler : ICommandHandler<SuspendUserCommand, Result>
{
    private readonly IUserRepository _userRepository;

    public SuspendUserCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result> Handle(SuspendUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken);
        if (user is null)
        {
            return Result.Failure(
                Error.NotFound("User.NotFound", "User not found"));
        }

        var suspendResult = user.Suspend(request.Reason);
        if (suspendResult.IsFailure)
            return suspendResult;

        await _userRepository.UpdateAsync(user, cancellationToken);

        return Result.Success();
    }
}
