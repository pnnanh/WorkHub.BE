using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Commands.DeactivateUser;

internal sealed class DeactivateUserCommandHandler : ICommandHandler<DeactivateUserCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUsersUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ITokenRevocationService _tokenRevocationService;
    private readonly ISessionTerminator _sessionTerminator;

    public DeactivateUserCommandHandler(
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUsersUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        ITokenRevocationService tokenRevocationService,
        ISessionTerminator sessionTerminator)
    {
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _tokenRevocationService = tokenRevocationService;
        _sessionTerminator = sessionTerminator;
    }

    public async Task<Result> Handle(DeactivateUserCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
        {
            return Result.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));
        }

        if (currentUserId != request.UserId && !_currentUserService.IsInRole(Roles.Admin))
        {
            return Result.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "Only the user or an admin can deactivate this account"));
        }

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
        await _tokenRevocationService.RevokeAllUserSessionsAsync(request.UserId, cancellationToken);
    await _sessionTerminator.TerminateUserSessionsAsync(request.UserId, request.Reason ?? "Account deactivated", cancellationToken);

        return Result.Success();
    }
}
