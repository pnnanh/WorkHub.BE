using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Users.Application.Queries.GetUserPreferences;
using Users.Application.ReadStores;

namespace Users.Application.Commands.UpdateUserPreferences;

internal sealed class UpdateUserPreferencesCommandHandler : ICommandHandler<UpdateUserPreferencesCommand, Result>
{
    private readonly IUserPreferencesStore _preferencesStore;
    private readonly ICurrentUserService _currentUserService;

    public UpdateUserPreferencesCommandHandler(
        IUserPreferencesStore preferencesStore,
        ICurrentUserService currentUserService)
    {
        _preferencesStore = preferencesStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result> Handle(UpdateUserPreferencesCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        if (currentUserId != request.UserId)
            return Result.Failure(Error.Forbidden(ErrorCodes.UserNotFound, "User preferences not found"));

        var preferences = new UserPreferencesDto(
            request.UserId,
            request.Theme,
            request.Language,
            request.TimeZone,
            request.EmailDigest,
            request.DateFormat);

        await _preferencesStore.SetAsync(preferences, cancellationToken);
        return Result.Success();
    }
}
