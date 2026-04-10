using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Application.Queries.GetHistory;

namespace Chat.Application.Queries.GetPinnedMessages;

public sealed record GetPinnedMessagesQuery(Guid RoomId) : IQuery<Result<List<MessageDto>>>;
