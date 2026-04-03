using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Chat.Application.Queries.GetRooms;

internal sealed class GetRoomsQueryHandler
    : IQueryHandler<GetRoomsQuery, Result<List<ChatRoomDto>>>
{
    private readonly IChatReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;

    public GetRoomsQueryHandler(
        IChatReadStore readStore,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<ChatRoomDto>>> Handle(
        GetRoomsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<ChatRoomDto>>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var dtos = await _readStore.GetRoomsByUserAsync(currentUserId, cancellationToken);

        return Result<List<ChatRoomDto>>.Success(dtos);
    }
}
