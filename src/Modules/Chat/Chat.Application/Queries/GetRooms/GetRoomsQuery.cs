using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Application.Queries.GetRoomMembers;
using SharedKernel.Domain.Enums;

namespace Chat.Application.Queries.GetRooms;

public sealed record ChatRoomDto(
    Guid Id,
    string? Name,
    ChatRoomType Type,
    Guid CreatorId,
    int MemberCount,
    DateTime CreatedAt,
    int UnreadCount,
    LastMessageDto? LastMessage,
    List<RoomMemberDto> Members,
    DateTime? MutedUntil);

public sealed record LastMessageDto(
    Guid MessageId,
    Guid SenderId,
    string? SenderName,
    string Content,
    DateTime SentAt);

public sealed record GetRoomsQuery : IQuery<Result<List<ChatRoomDto>>>;
