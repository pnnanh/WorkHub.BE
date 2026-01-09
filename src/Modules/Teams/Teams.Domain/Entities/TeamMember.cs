using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Teams.Domain.Entities;

public sealed class TeamMember : Entity<Guid>
{
    public Guid TeamId { get; private set; }
    public Guid UserId { get; private set; }
    public TeamMemberRole Role { get; private set; }
    public DateTime JoinedAt { get; private set; }

    private TeamMember() { } // EF Core

    internal TeamMember(
        Guid id,
        Guid teamId,
        Guid userId,
        TeamMemberRole role,
        DateTime joinedAt) : base(id)
    {
        TeamId = teamId;
        UserId = userId;
        Role = role;
        JoinedAt = joinedAt;
    }

    internal void UpdateRole(TeamMemberRole newRole)
    {
        Role = newRole;
    }
}
