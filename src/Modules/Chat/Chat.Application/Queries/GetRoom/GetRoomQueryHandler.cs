using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Application.Queries.GetRoom;
using Chat.Application.Queries.GetRooms;
using Chat.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Chat.Application.Queries.GetRoom;

internal sealed class GetRoomQueryHandler : IQueryHandler<GetRoomQuery, Result<ChatRoomDto>>
{
    private readonly IChatReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;

    public GetRoomQueryHandler(IChatReadStore readStore, ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<ChatRoomDto>> Handle(GetRoomQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<ChatRoomDto>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var room = await _readStore.GetRoomAsync(request.RoomId, currentUserId, cancellationToken);

        if (room is null)
            return Result<ChatRoomDto>.Failure(Error.NotFound(ErrorCodes.ChatRoomNotFound, "Chat room not found"));

        return Result<ChatRoomDto>.Success(room);
    }
}
