using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Users.Application.ReadStores;

namespace Users.Application.Queries.GetUserPreferences;

internal sealed class GetUserPreferencesQueryHandler : IQueryHandler<GetUserPreferencesQuery, Result<UserPreferencesDto>>
{
    private readonly IUserPreferencesStore _preferencesStore;
    private readonly ICurrentUserService _currentUserService;

    public GetUserPreferencesQueryHandler(
        IUserPreferencesStore preferencesStore,
        ICurrentUserService currentUserService)
    {
        _preferencesStore = preferencesStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<UserPreferencesDto>> Handle(GetUserPreferencesQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<UserPreferencesDto>.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        if (currentUserId != request.UserId)
            return Result<UserPreferencesDto>.Failure(
                Error.Forbidden(ErrorCodes.UserNotFound, "User preferences not found"));

        var preferences = await _preferencesStore.GetAsync(request.UserId, cancellationToken);
        return Result<UserPreferencesDto>.Success(preferences);
    }
}
