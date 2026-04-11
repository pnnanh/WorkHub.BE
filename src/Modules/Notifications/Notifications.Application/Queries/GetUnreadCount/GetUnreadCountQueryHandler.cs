using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Application.ReadStores;

namespace Notifications.Application.Queries.GetUnreadCount;

internal sealed class GetUnreadCountQueryHandler : IQueryHandler<GetUnreadCountQuery, Result<int>>
{
    private readonly INotificationReadStore _readStore;

    public GetUnreadCountQueryHandler(INotificationReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<int>> Handle(GetUnreadCountQuery request, CancellationToken cancellationToken)
    {
        var count = await _readStore.GetUnreadCountAsync(request.UserId, cancellationToken);

        return Result<int>.Success(count);
    }
}
