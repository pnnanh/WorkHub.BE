using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Queries.GetUserProfile;

internal sealed class GetUserProfileQueryHandler : IQueryHandler<GetUserProfileQuery, Result<UserProfileDto>>
{
    private readonly IUserRepository _repository;

    public GetUserProfileQueryHandler(IUserRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<UserProfileDto>> Handle(GetUserProfileQuery query, CancellationToken ct)
    {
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
