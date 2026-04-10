using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Chat.Domain.Entities;

public sealed class RoomMember : Entity<Guid>
{
    public Guid ChatRoomId { get; private set; }
    public Guid UserId { get; private set; }
    public RoomMemberRole Role { get; private set; }
    public DateTime JoinedAt { get; private set; }
    public Guid? LastReadMessageId { get; private set; }
    public bool IsMuted { get; private set; }
    public DateTime? MutedUntil { get; private set; }

    private RoomMember() { } // EF Core

    internal RoomMember(
        Guid id,
        Guid chatRoomId,
        Guid userId,
        RoomMemberRole role,
        DateTime utcNow) : base(id)
    {
        ChatRoomId = chatRoomId;
        UserId = userId;
        Role = role;
        JoinedAt = utcNow;
    }

    internal void UpdateLastRead(Guid messageId)
        {
            LastReadMessageId = messageId;
        }

        internal void PromoteToAdmin()
        {
            if (Role == RoomMemberRole.Member)
                Role = RoomMemberRole.Admin;
        }

        internal void UpdateRole(RoomMemberRole newRole)
        {
            Role = newRole;
        }

        internal void Mute(DateTime? mutedUntil)
        {
            IsMuted = true;
            MutedUntil = mutedUntil;
        }

        internal void Unmute()
        {
            IsMuted = false;
            MutedUntil = null;
        }
    }
