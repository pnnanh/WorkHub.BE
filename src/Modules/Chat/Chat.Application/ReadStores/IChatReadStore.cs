using Chat.Application.Queries.GetHistory;
using Chat.Application.Queries.GetRoomMembers;
using Chat.Application.Queries.GetRooms;
using Chat.Application.Queries.SearchMessages;

namespace Chat.Application.ReadStores;

public interface IChatReadStore
{
    Task<List<ChatRoomDto>> GetRoomsByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ChatRoomDto?> GetRoomAsync(
        Guid roomId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<List<MessageDto>> GetMessagesByRoomAsync(
        Guid roomId,
        int pageSize,
        Guid? beforeMessageId,
        CancellationToken cancellationToken = default);

    Task<(List<SearchMessageDto> Messages, int TotalCount)> SearchMessagesAsync(
        Guid roomId,
        string searchTerm,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<List<RoomMemberDto>> GetRoomMembersAsync(
        Guid roomId,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(
        Guid roomId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<List<MessageDto>> GetThreadRepliesAsync(
        Guid roomId,
        Guid parentMessageId,
        int pageSize,
        Guid? beforeMessageId,
        CancellationToken cancellationToken = default);

    Task<List<MessageDto>> GetPinnedMessagesAsync(
        Guid roomId,
        CancellationToken cancellationToken = default);
}
