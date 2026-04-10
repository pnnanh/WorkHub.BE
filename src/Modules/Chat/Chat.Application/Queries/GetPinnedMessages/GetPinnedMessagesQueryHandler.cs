using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Application.Queries.GetHistory;
using Chat.Application.ReadStores;

namespace Chat.Application.Queries.GetPinnedMessages;

internal sealed class GetPinnedMessagesQueryHandler
    : IQueryHandler<GetPinnedMessagesQuery, Result<List<MessageDto>>>
{
    private readonly IChatReadStore _readStore;

    public GetPinnedMessagesQueryHandler(IChatReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<List<MessageDto>>> Handle(
        GetPinnedMessagesQuery request,
        CancellationToken cancellationToken)
    {
        var messages = await _readStore.GetPinnedMessagesAsync(request.RoomId, cancellationToken);
        return Result<List<MessageDto>>.Success(messages);
    }
}
