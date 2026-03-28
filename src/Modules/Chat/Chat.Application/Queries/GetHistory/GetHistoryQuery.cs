using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Queries.GetHistory;

public sealed record GetHistoryQuery(
    Guid RoomId,
    int PageSize,
    Guid? BeforeMessageId) : IQuery<Result<List<MessageDto>>>;
