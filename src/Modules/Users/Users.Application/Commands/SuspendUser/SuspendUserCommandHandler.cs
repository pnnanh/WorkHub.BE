using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Commands.SuspendUser;

internal sealed class SuspendUserCommandHandler : ICommandHandler<SuspendUserCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUsersUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public SuspendUserCommandHandler(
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

    public async Task<Result> Handle(SuspendUserCommand request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsInRole(Roles.Admin))
        {
            return Result.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "Only admins can suspend users"));
        }

        var user = await _userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken);
        if (user is null)
        {
            return Result.Failure(
                Error.NotFound(ErrorCodes.UserNotFound, "User not found"));
        }

        var suspendResult = user.Suspend(request.Reason, _dateTimeProvider.UtcNow);
        if (suspendResult.IsFailure)
            return suspendResult;

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
