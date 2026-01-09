using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Chat.Application.Queries.GetHistory;

public sealed record GetHistoryQuery(
    Guid RoomId,
    int PageSize,
    Guid? BeforeMessageId) : IQuery<Result<List<MessageDto>>>;
