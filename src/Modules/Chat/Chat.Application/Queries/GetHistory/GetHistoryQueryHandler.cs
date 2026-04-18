using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Application.ReadStores;
using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Chat.Application.Queries.GetHistory;

internal sealed class GetHistoryQueryHandler
    : IQueryHandler<GetHistoryQuery, Result<List<MessageDto>>>
{
    private readonly IChatReadStore _readStore;
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetHistoryQueryHandler(
        IChatReadStore readStore,
        IChatRoomRepository chatRoomRepository,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _chatRoomRepository = chatRoomRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<MessageDto>>> Handle(
        GetHistoryQuery request,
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

        var dtos = await _readStore.GetMessagesByRoomAsync(
            request.RoomId,
            request.PageSize,
            request.BeforeMessageId,
            cancellationToken);

        return Result<List<MessageDto>>.Success(dtos);
    }
}
