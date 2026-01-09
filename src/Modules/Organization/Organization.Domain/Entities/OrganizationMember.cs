using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Organization.Domain.Entities;

public sealed class OrganizationMember : Entity<Guid>
{
    public Guid OrganizationId { get; private set; }
    public Guid UserId { get; private set; }
    public OrganizationMemberRole Role { get; private set; }
    public DateTime JoinedAt { get; private set; }

    private OrganizationMember() { } // EF Core

    internal OrganizationMember(
        Guid id,
        Guid organizationId,
        Guid userId,
        OrganizationMemberRole role,
        DateTime joinedAt) : base(id)
    {
        OrganizationId = organizationId;
        UserId = userId;
        Role = role;
        JoinedAt = joinedAt;
    }

    internal void UpdateRole(OrganizationMemberRole newRole)
    {
        Role = newRole;
    }
}
