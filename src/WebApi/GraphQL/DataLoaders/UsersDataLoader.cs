using GreenDonut;
using BuildingBlocks.Cqrs;
using Users.Application.Queries.GetUserProfile;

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
        // TODO: Create GetUsersByIdsQuery for batch loading
        // For now, load one by one (will be optimized later)
        var users = new Dictionary<Guid, UserProfileDto>();

        foreach (var userId in userIds)
        {
            var query = new GetUserProfileQuery(userId);
            var result = await _sender.Send(query, cancellationToken);

            if (result.IsSuccess && result.Value != null)
            {
                users[userId] = result.Value;
            }
        }

        return users;
    }
}
