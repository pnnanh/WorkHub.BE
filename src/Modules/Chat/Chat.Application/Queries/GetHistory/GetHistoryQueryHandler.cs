using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Chat.Domain.Repositories;

namespace Chat.Application.Queries.GetHistory;

internal sealed class GetHistoryQueryHandler
    : IQueryHandler<GetHistoryQuery, Result<List<MessageDto>>>
{
    private readonly IMessageRepository _messageRepository;

    public GetHistoryQueryHandler(IMessageRepository messageRepository)
    {
        _messageRepository = messageRepository;
    }

    public async Task<Result<List<MessageDto>>> Handle(
        GetHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var messages = await _messageRepository.GetByRoomIdAsync(
            request.RoomId,
            request.PageSize,
            request.BeforeMessageId,
            cancellationToken);

        var dtos = messages.Select(m => new MessageDto(
            m.Id.Value,
            m.SenderId,
            m.IsDeleted ? "[Deleted]" : m.Content.Value,
            m.IsDeleted ? new List<string>() : m.AttachmentUrls,
            m.SentAt,
            m.EditedAt,
            m.IsDeleted,
            m.Reactions.Select(r => new MessageReactionDto(r.UserId, r.Reaction)).ToList()
        )).ToList();

        return Result<List<MessageDto>>.Success(dtos);
    }
}
