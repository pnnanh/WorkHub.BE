using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Commands.ActivateUser;

internal sealed class ActivateUserCommandHandler : ICommandHandler<ActivateUserCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUsersUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public ActivateUserCommandHandler(
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUsersUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result> Handle(ActivateUserCommand request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsInRole(Roles.Admin))
        {
            return Result.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "Only admins can activate users"));
        }

        var user = await _userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken);
        if (user is null)
        {
            return Result.Failure(
                Error.NotFound(ErrorCodes.UserNotFound, "User not found"));
        }

        var activateResult = user.Activate(_dateTimeProvider.UtcNow);
        if (activateResult.IsFailure)
            return activateResult;

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
