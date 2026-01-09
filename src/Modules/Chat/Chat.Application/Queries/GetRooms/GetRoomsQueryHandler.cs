using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Chat.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Chat.Application.Queries.GetRooms;

internal sealed class GetRoomsQueryHandler
    : IQueryHandler<GetRoomsQuery, Result<List<ChatRoomDto>>>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetRoomsQueryHandler(
        IChatRoomRepository chatRoomRepository,
        ICurrentUserService currentUserService)
    {
        _chatRoomRepository = chatRoomRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<ChatRoomDto>>> Handle(
        GetRoomsQuery request,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var rooms = await _chatRoomRepository.GetByUserIdAsync(currentUserId, cancellationToken);

        var dtos = rooms.Select(r => new ChatRoomDto(
            r.Id.Value,
            r.Name,
            r.Type,
            r.CreatorId,
            r.Members.Count,
            r.CreatedAt
        )).ToList();

        return Result<List<ChatRoomDto>>.Success(dtos);
    }
}
