using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Application.ReadStores;

namespace Chat.Application.Queries.GetHistory;

internal sealed class GetHistoryQueryHandler
    : IQueryHandler<GetHistoryQuery, Result<List<MessageDto>>>
{
    private readonly IChatReadStore _readStore;

    public GetHistoryQueryHandler(IChatReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<List<MessageDto>>> Handle(
        GetHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var dtos = await _readStore.GetMessagesByRoomAsync(
            request.RoomId,
            request.PageSize,
            request.BeforeMessageId,
            cancellationToken);

        return Result<List<MessageDto>>.Success(dtos);
    }
}
