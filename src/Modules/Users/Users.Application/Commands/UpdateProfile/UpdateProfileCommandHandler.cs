using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;
using SharedKernel.Domain.ValueObjects;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Commands.UpdateProfile;

internal sealed class UpdateProfileCommandHandler : ICommandHandler<UpdateProfileCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IUsersUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ICurrentUserService _currentUserService;

    public UpdateProfileCommandHandler(
        IUserRepository userRepository,
        IUsersUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        ICurrentUserService currentUserService)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _currentUserService = currentUserService;
    }

    public async Task<Result> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
        {
            return Result.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));
        }

        if (currentUserId != request.UserId && !_currentUserService.IsInRole(Roles.Admin))
        {
            return Result.Failure(
                Error.Forbidden(ErrorCodes.UserNotFound, "User profile not found"));
        }

        var user = await _userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken);
        if (user is null)
        {
            return Result.Failure(
                Error.NotFound(ErrorCodes.UserNotFound, "User not found"));
        }

        PhoneNumber? phone = null;
        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            var phoneResult = PhoneNumber.Create(request.PhoneNumber);
            if (phoneResult.IsFailure)
                return Result.Failure(phoneResult.Error);
            
            phone = phoneResult.Value;
        }

        var updateResult = user.UpdateProfile(
            request.FirstName,
            request.LastName,
            phone,
            request.Avatar,
            request.Bio,
            _dateTimeProvider.UtcNow);

        if (updateResult.IsFailure)
            return updateResult;

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
