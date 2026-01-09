using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Chat.Domain.Events;

public sealed record ChatRoomCreatedDomainEvent(
    Guid ChatRoomId,
    string? Name,
    ChatRoomType Type,
    Guid CreatorId,
    List<Guid> MemberIds) : DomainEvent;

public sealed record RoomMemberAddedDomainEvent(
    Guid ChatRoomId,
    Guid UserId) : DomainEvent;

public sealed record RoomMemberRemovedDomainEvent(
    Guid ChatRoomId,
    Guid UserId) : DomainEvent;

public sealed record MemberLeftRoomDomainEvent(
    Guid ChatRoomId,
    Guid UserId) : DomainEvent;

public sealed record MessageSentDomainEvent(
    Guid MessageId,
    Guid ChatRoomId,
    Guid SenderId,
    string Content) : DomainEvent;

public sealed record MessageEditedDomainEvent(
    Guid MessageId,
    string NewContent) : DomainEvent;

public sealed record MessageDeletedDomainEvent(
    Guid MessageId,
    Guid ChatRoomId) : DomainEvent;

public sealed record MessageReactedDomainEvent(
    Guid MessageId,
    Guid UserId,
    Reaction Reaction) : DomainEvent;

public sealed record MessagesReadDomainEvent(
    Guid ChatRoomId,
    Guid UserId,
    Guid LastReadMessageId) : DomainEvent;
