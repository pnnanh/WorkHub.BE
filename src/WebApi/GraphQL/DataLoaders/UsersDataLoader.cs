using GreenDonut;
using BuildingBlocks.Cqrs;
using Users.Application.Queries.GetUserProfile;
using Users.Application.Queries.GetUsersByIds;

namespace WebApi.GraphQL.DataLoaders;

/// <summary>
/// DataLoader for batch loading users
/// Prevents N+1 queries when loading multiple users
/// </summary>
public class UsersDataLoader : BatchDataLoader<Guid, UserProfileDto>
{
    private readonly IRequestSender _sender;

    public UsersDataLoader(
        IRequestSender sender,
        IBatchScheduler batchScheduler,
        DataLoaderOptions? options = null)
        : base(batchScheduler, options ?? new DataLoaderOptions())
    {
        _sender = sender;
    }

    protected override async Task<IReadOnlyDictionary<Guid, UserProfileDto>> LoadBatchAsync(
        IReadOnlyList<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var query = new GetUsersByIdsQuery(userIds);
        var result = await _sender.Send(query, cancellationToken);

        if (!result.IsSuccess || result.Value is null)
            return new Dictionary<Guid, UserProfileDto>();

        return result.Value.ToDictionary(u => u.Id);
    }
}
