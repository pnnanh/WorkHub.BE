using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Commands.DeactivateUser;

internal sealed class DeactivateUserCommandHandler : ICommandHandler<DeactivateUserCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IUsersUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public DeactivateUserCommandHandler(
        IUserRepository userRepository,
        IUsersUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result> Handle(DeactivateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken);
        if (user is null)
        {
            return Result.Failure(
                Error.NotFound(ErrorCodes.UserNotFound, "User not found"));
        }

        var deactivateResult = user.Deactivate(request.Reason, _dateTimeProvider.UtcNow);
        if (deactivateResult.IsFailure)
            return deactivateResult;

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
