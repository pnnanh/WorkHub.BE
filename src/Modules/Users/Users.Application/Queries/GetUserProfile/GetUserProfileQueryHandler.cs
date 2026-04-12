using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Queries.GetUserProfile;

internal sealed class GetUserProfileQueryHandler : IQueryHandler<GetUserProfileQuery, Result<UserProfileDto>>
{
    private readonly IUserRepository _repository;
    private readonly ICurrentUserService _currentUserService;

    public GetUserProfileQueryHandler(
        IUserRepository repository,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<UserProfileDto>> Handle(GetUserProfileQuery query, CancellationToken ct)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<UserProfileDto>.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        if (currentUserId != query.UserId && !_currentUserService.IsInRole(Roles.Admin))
            return Result<UserProfileDto>.Failure(
                Error.Forbidden(ErrorCodes.UserNotFound, "User profile not found"));

        var user = await _repository.GetByIdAsync(new UserId(query.UserId), ct);
        if (user is null)
            return Result<UserProfileDto>.Failure(Error.NotFound(ErrorCodes.UserNotFound, "User not found"));

        var dto = new UserProfileDto(
            user.Id.Value,
            user.Email.Value,
            user.FirstName,
            user.LastName,
            user.Status,
            user.Phone?.Value,
            user.Avatar,
            user.Bio,
            user.CreatedAt,
            user.UpdatedAt);

        return Result<UserProfileDto>.Success(dto);
    }
}
