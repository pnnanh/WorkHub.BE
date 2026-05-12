using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Users.Application.Queries.GetUserProfile;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Queries.GetUsersByIds;

internal sealed class GetUsersByIdsQueryHandler
    : IQueryHandler<GetUsersByIdsQuery, Result<List<UserProfileDto>>>
{
    private readonly IUserRepository _repository;

    public GetUsersByIdsQueryHandler(IUserRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<List<UserProfileDto>>> Handle(
        GetUsersByIdsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.UserIds.Count == 0)
            return Result<List<UserProfileDto>>.Success(new List<UserProfileDto>());

        var ids = request.UserIds.Select(id => new UserId(id)).ToList();
        var users = await _repository.GetByIdsAsync(ids, cancellationToken);

        var dtos = users.Select(user => new UserProfileDto(
            user.Id.Value,
            user.Email.Value,
            user.FirstName,
            user.LastName,
            user.Status,
            user.Phone?.Value,
            user.Avatar,
            user.Bio,
            user.CreatedAt,
            user.UpdatedAt,
            Array.Empty<string>())).ToList();

        return Result<List<UserProfileDto>>.Success(dtos);
    }
}
