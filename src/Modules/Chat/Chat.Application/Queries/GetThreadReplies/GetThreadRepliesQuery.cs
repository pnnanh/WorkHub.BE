using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Application.Queries.GetHistory;

namespace Chat.Application.Queries.GetThreadReplies;

public sealed record GetThreadRepliesQuery(
    Guid RoomId,
    Guid ParentMessageId,
    int PageSize = 50,
    Guid? BeforeMessageId = null) : IQuery<Result<List<MessageDto>>>;
