using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Application.Queries.GetHistory;
using Chat.Application.ReadStores;
using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Chat.Application.Queries.GetPinnedMessages;

internal sealed class GetPinnedMessagesQueryHandler
    : IQueryHandler<GetPinnedMessagesQuery, Result<List<MessageDto>>>
{
    private readonly IChatReadStore _readStore;
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetPinnedMessagesQueryHandler(
        IChatReadStore readStore,
        IChatRoomRepository chatRoomRepository,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _chatRoomRepository = chatRoomRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<MessageDto>>> Handle(
        GetPinnedMessagesQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<MessageDto>>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        var room = await _chatRoomRepository.GetByIdAsync(
            ChatRoomId.From(request.RoomId), cancellationToken);

        if (room is null)
            return Result<List<MessageDto>>.Failure(
                Error.NotFound(ErrorCodes.ChatRoomNotFound, "Chat room not found"));

        if (!room.IsMember(currentUserId))
            return Result<List<MessageDto>>.Failure(
                Error.Forbidden(ErrorCodes.ChatRoomNotMember, "You are not a member of this chat room"));

        var messages = await _readStore.GetPinnedMessagesAsync(request.RoomId, cancellationToken);
        return Result<List<MessageDto>>.Success(messages);
    }
}
