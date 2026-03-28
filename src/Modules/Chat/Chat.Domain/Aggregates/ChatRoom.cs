using BuildingBlocks.Domain;
using BuildingBlocks.Results;
using Chat.Domain.Entities;
using Chat.Domain.Events;
using SharedKernel.Domain.Enums;

namespace Chat.Domain.Aggregates;

public sealed class ChatRoom : AggregateRoot<ChatRoomId>
{
    private readonly List<RoomMember> _members = new();

    public string? Name { get; private set; }
    public ChatRoomType Type { get; private set; }
    public Guid CreatorId { get; private set; }
    public new DateTime CreatedAt { get; private set; }
    public IReadOnlyCollection<RoomMember> Members => _members.AsReadOnly();

    private ChatRoom() { } // EF Core

    private ChatRoom(
        ChatRoomId id,
        string? name,
        ChatRoomType type,
        Guid creatorId,
        DateTime utcNow) : base(id)
    {
        Name = name;
        Type = type;
        CreatorId = creatorId;
        CreatedAt = utcNow;
    }

    public static Result<ChatRoom> Create(
        string? name,
        ChatRoomType type,
        Guid creatorId,
        List<Guid> memberIds,
        DateTime utcNow)
    {
        // Validation
        if (type == ChatRoomType.Direct && memberIds.Count != 2)
            return Result<ChatRoom>.Failure(
                Error.Validation("ChatRoom.DirectRoomMembers", "Direct chat must have exactly 2 members"));

        if (type == ChatRoomType.Group && memberIds.Count < 2)
            return Result<ChatRoom>.Failure(
                Error.Validation("ChatRoom.GroupMinMembers", "Group chat must have at least 2 members"));

        if (type == ChatRoomType.Group && string.IsNullOrWhiteSpace(name))
            return Result<ChatRoom>.Failure(
                Error.Validation("ChatRoom.GroupNameRequired", "Group chat must have a name"));

        if (!string.IsNullOrWhiteSpace(name) && name.Length > 100)
            return Result<ChatRoom>.Failure(
                Error.Validation("ChatRoom.NameTooLong", "Room name cannot exceed 100 characters"));

        var id = ChatRoomId.New();
        var chatRoom = new ChatRoom(id, name, type, creatorId, utcNow);

        // Add creator as Creator role
        chatRoom._members.Add(new RoomMember(
            Guid.NewGuid(),
            id.Value,
            creatorId,
            RoomMemberRole.Creator,
            utcNow));

        // Add other members
        foreach (var memberId in memberIds.Where(m => m != creatorId).Distinct())
        {
            chatRoom._members.Add(new RoomMember(
                Guid.NewGuid(),
                id.Value,
                memberId,
                RoomMemberRole.Member,
                utcNow));
        }

        chatRoom.RaiseDomainEvent(new ChatRoomCreatedDomainEvent(
            id.Value,
            name,
            type,
            creatorId,
            memberIds));

        return Result<ChatRoom>.Success(chatRoom);
    }

    public Result AddMember(Guid userId, DateTime utcNow)
    {
        if (Type == ChatRoomType.Direct)
            return Result.Failure(
                Error.Validation("ChatRoom.CannotAddToDirectChat", "Cannot add members to direct chat"));

        if (_members.Any(m => m.UserId == userId))
            return Result.Failure(
                Error.Validation("ChatRoom.MemberAlreadyExists", "User is already a member"));

        _members.Add(new RoomMember(
            Guid.NewGuid(),
            Id.Value,
            userId,
            RoomMemberRole.Member,
            utcNow));

        RaiseDomainEvent(new RoomMemberAddedDomainEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result RemoveMember(Guid userId)
    {
        if (Type == ChatRoomType.Direct)
            return Result.Failure(
                Error.Validation("ChatRoom.CannotRemoveFromDirectChat", "Cannot remove members from direct chat"));

        if (userId == CreatorId)
            return Result.Failure(
                Error.Validation("ChatRoom.CannotRemoveCreator", "Cannot remove the creator"));

        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
            return Result.Failure(
                Error.NotFound("ChatRoom.MemberNotFound", "Member not found"));

        _members.Remove(member);

        RaiseDomainEvent(new RoomMemberRemovedDomainEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result UpdateLastRead(Guid userId, Guid messageId)
    {
        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
            return Result.Failure(
                Error.NotFound("ChatRoom.MemberNotFound", "Member not found"));

        member.UpdateLastRead(messageId);

        RaiseDomainEvent(new MessagesReadDomainEvent(Id.Value, userId, messageId));

        return Result.Success();
    }

    public bool IsMember(Guid userId)
    {
        return _members.Any(m => m.UserId == userId);
    }

    public Result Leave(Guid userId)
    {
        // Cannot leave if creator
        if (userId == CreatorId)
            return Result.Failure(
                Error.Validation("ChatRoom.CreatorCannotLeave", "Creator cannot leave the room. Transfer leadership first."));

        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
            return Result.Failure(
                Error.NotFound("ChatRoom.MemberNotFound", "User is not a member of this room"));

        _members.Remove(member);

        RaiseDomainEvent(new MemberLeftRoomDomainEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result CanAddMember(Guid requestingUserId)
    {
        // Only Creator or Admin can add members
        var member = _members.FirstOrDefault(m => m.UserId == requestingUserId);
        if (member is null)
            return Result.Failure(
                Error.Validation("ChatRoom.NotMember", "User is not a member"));

        if (member.Role != RoomMemberRole.Creator && member.Role != RoomMemberRole.Admin)
            return Result.Failure(
                Error.Validation("ChatRoom.InsufficientPermission", "Only creators and admins can add members"));

        return Result.Success();
    }

    public Result CanRemoveMember(Guid requestingUserId)
        {
            // Only Creator or Admin can remove members
            var member = _members.FirstOrDefault(m => m.UserId == requestingUserId);
            if (member is null)
                return Result.Failure(
                    Error.Validation("ChatRoom.NotMember", "User is not a member"));

            if (member.Role != RoomMemberRole.Creator && member.Role != RoomMemberRole.Admin)
                return Result.Failure(
                    Error.Validation("ChatRoom.InsufficientPermission", "Only creators and admins can remove members"));

            return Result.Success();
        }

        public Result TransferCreator(Guid currentUserId, Guid newCreatorId)
        {
            if (Type == ChatRoomType.Direct)
                return Result.Failure(
                    Error.Validation("ChatRoom.CannotTransferInDirectChat", "Cannot transfer creator in direct chat"));

            if (currentUserId != CreatorId)
                return Result.Failure(
                    Error.Forbidden("ChatRoom.NotCreator", "Only the current creator can transfer ownership"));

            if (currentUserId == newCreatorId)
                return Result.Failure(
                    Error.Validation("ChatRoom.CannotTransferToSelf", "Cannot transfer to yourself"));

            var newCreatorMember = _members.FirstOrDefault(m => m.UserId == newCreatorId);
            if (newCreatorMember is null)
                return Result.Failure(
                    Error.Validation("ChatRoom.NewCreatorNotMember", "New creator must be a member of the room"));

            var currentCreatorMember = _members.FirstOrDefault(m => m.UserId == currentUserId);
            if (currentCreatorMember is not null)
            {
                currentCreatorMember.UpdateRole(RoomMemberRole.Admin);
            }

            newCreatorMember.UpdateRole(RoomMemberRole.Creator);
            CreatorId = newCreatorId;

            RaiseDomainEvent(new RoomCreatorTransferredDomainEvent(Id.Value, currentUserId, newCreatorId));

            return Result.Success();
        }

        public Result ChangeMemberRole(Guid requestingUserId, Guid targetUserId, RoomMemberRole newRole)
        {
            if (Type == ChatRoomType.Direct)
                return Result.Failure(
                    Error.Validation("ChatRoom.CannotChangeRoleInDirectChat", "Cannot change roles in direct chat"));

            if (requestingUserId != CreatorId)
                return Result.Failure(
                    Error.Forbidden("ChatRoom.OnlyCreatorCanChangeRole", "Only the creator can change member roles"));

            if (targetUserId == CreatorId)
                return Result.Failure(
                    Error.Validation("ChatRoom.CannotChangeCreatorRole", "Cannot change the creator's role"));

            if (newRole == RoomMemberRole.Creator)
                return Result.Failure(
                    Error.Validation("ChatRoom.UseTransferForCreator", "Use transfer creator to change creator"));

            var targetMember = _members.FirstOrDefault(m => m.UserId == targetUserId);
            if (targetMember is null)
                return Result.Failure(
                    Error.NotFound("ChatRoom.MemberNotFound", "Member not found"));

            targetMember.UpdateRole(newRole);

            RaiseDomainEvent(new MemberRoleChangedDomainEvent(Id.Value, targetUserId, newRole));

            return Result.Success();
        }

        public Result UpdateDetails(Guid requestingUserId, string? newName)
        {
            if (Type == ChatRoomType.Direct)
                return Result.Failure(
                    Error.Validation("ChatRoom.CannotUpdateDirectChat", "Cannot update direct chat details"));

            var member = _members.FirstOrDefault(m => m.UserId == requestingUserId);
            if (member is null)
                return Result.Failure(
                    Error.Validation("ChatRoom.NotMember", "User is not a member"));

            if (member.Role != RoomMemberRole.Creator && member.Role != RoomMemberRole.Admin)
                return Result.Failure(
                    Error.Forbidden("ChatRoom.InsufficientPermission", "Only creators and admins can update room details"));

            if (!string.IsNullOrWhiteSpace(newName) && newName.Length > 100)
                return Result.Failure(
                    Error.Validation("ChatRoom.NameTooLong", "Room name cannot exceed 100 characters"));

            Name = newName;

            RaiseDomainEvent(new ChatRoomUpdatedDomainEvent(Id.Value, newName));

            return Result.Success();
        }
    }
