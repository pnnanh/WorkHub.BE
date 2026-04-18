using BuildingBlocks.Domain;
using BuildingBlocks.IntegrationEvents;
using BuildingBlocks.Persistence;
using BuildingBlocks.Results;
using Teams.Domain.Entities;
using Teams.Domain.Events;
using Teams.Domain.ValueObjects;
using SharedKernel.Domain.Enums;

namespace Teams.Domain.Aggregates;

public sealed class Team : AggregateRoot<TeamId>, IOrganizationScoped, ISoftDeletable
{
    private readonly List<TeamMember> _members = new();

    public Guid OrganizationId { get; private set; }
    public TeamName Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public Guid LeadId { get; private set; }
    public TeamStatus Status { get; private set; }
    public IReadOnlyCollection<TeamMember> Members => _members.AsReadOnly();

    private Team() { } // EF Core

    private Team(
        TeamId id,
        Guid organizationId,
        TeamName name,
        string? description,
        Guid leadId,
        DateTime utcNow) : base(id)
    {
        OrganizationId = organizationId;
        Name = name;
        Description = description;
        LeadId = leadId;
        Status = TeamStatus.Active;

        // Lead becomes a member
        var memberId = Guid.NewGuid();
        _members.Add(new TeamMember(
            memberId,
            id.Value,
            leadId,
            TeamMemberRole.Lead,
            utcNow));
    }

    public static Result<Team> Create(
        Guid organizationId,
        string name,
        string? description,
        Guid leadId,
        DateTime utcNow)
    {
        var nameResult = TeamName.Create(name);
        if (nameResult.IsFailure)
            return Result<Team>.Failure(nameResult.Error);

        var id = TeamId.New();
        var team = new Team(id, organizationId, nameResult.Value, description, leadId, utcNow);

        team.RaiseDomainEvent(new TeamCreatedDomainEvent(
            id.Value,
            organizationId,
            nameResult.Value.Value,
            leadId));

        return Result<Team>.Success(team);
    }

    public Result Update(string name, string? description)
    {
        if (Status == TeamStatus.Archived)
            return Result.Failure(
                Error.Validation(ErrorCodes.TeamArchived, "Cannot update archived team"));

        var nameResult = TeamName.Create(name);
        if (nameResult.IsFailure)
            return Result.Failure(nameResult.Error);

        Name = nameResult.Value;
        Description = description;

        RaiseDomainEvent(new TeamUpdatedDomainEvent(Id.Value, name));

        return Result.Success();
    }

    public Result AddMember(Guid userId, Guid requestingUserId, DateTime utcNow)
    {
        if (Status == TeamStatus.Archived)
            return Result.Failure(
                Error.Validation(ErrorCodes.TeamArchived, "Cannot add members to archived team"));

        // Check if requesting user is lead
        if (requestingUserId != LeadId)
            return Result.Failure(
                Error.Forbidden(ErrorCodes.TeamInsufficientPermissions, "Only team lead can add members"));

        // Check if user is already a member
        if (_members.Any(m => m.UserId == userId))
            return Result.Failure(
                Error.Validation(ErrorCodes.TeamMemberAlreadyExists, "User is already a member of this team"));

        var memberId = Guid.NewGuid();
        _members.Add(new TeamMember(
            memberId,
            Id.Value,
            userId,
            TeamMemberRole.Member,
            utcNow));

        RaiseDomainEvent(new TeamMemberAddedDomainEvent(Id.Value, userId));
        RaiseDomainEvent(new TeamMemberAddedIntegrationEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result RemoveMember(Guid userId, Guid requestingUserId, bool isOrgAdmin = false)
    {
        if (Status == TeamStatus.Archived)
            return Result.Failure(
                Error.Validation(ErrorCodes.TeamArchived, "Cannot remove members from archived team"));

        // Check if requesting user is lead or org admin/owner
        if (requestingUserId != LeadId && !isOrgAdmin)
            return Result.Failure(
                Error.Forbidden(ErrorCodes.TeamInsufficientPermissions, "Only team lead or organization admin can remove members"));

        // Cannot remove the lead
        if (userId == LeadId)
            return Result.Failure(
                Error.Validation(ErrorCodes.TeamCannotRemoveLead, "Cannot remove team lead. Transfer leadership first."));

        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.TeamMemberNotFound, "Member not found"));

        _members.Remove(member);

        RaiseDomainEvent(new TeamMemberRemovedDomainEvent(Id.Value, userId));
        RaiseDomainEvent(new TeamMemberRemovedIntegrationEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result RemoveMemberForSystem(Guid userId)
    {
        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
            return Result.Success();

        if (LeadId == userId)
        {
            var replacementLead = _members.FirstOrDefault(m => m.UserId != userId);
            if (replacementLead is null)
            {
                Status = TeamStatus.Archived;
                LeadId = Guid.Empty;
                RaiseDomainEvent(new TeamArchivedDomainEvent(Id.Value));
                RaiseDomainEvent(new TeamArchivedIntegrationEvent(Id.Value));
            }
            else
            {
                replacementLead.UpdateRole(TeamMemberRole.Lead);
                LeadId = replacementLead.UserId;
            }
        }

        _members.Remove(member);

        RaiseDomainEvent(new TeamMemberRemovedDomainEvent(Id.Value, userId));
        RaiseDomainEvent(new TeamMemberRemovedIntegrationEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result TransferLead(Guid newLeadId, Guid requestingUserId)
    {
        if (Status == TeamStatus.Archived)
            return Result.Failure(
                Error.Validation(ErrorCodes.TeamArchived, "Cannot transfer leadership of archived team"));

        // Only current lead can transfer
        if (requestingUserId != LeadId)
            return Result.Failure(
                Error.Forbidden(ErrorCodes.TeamInsufficientPermissions, "Only current team lead can transfer leadership"));

        // New lead must be a member
        var newLeadMember = _members.FirstOrDefault(m => m.UserId == newLeadId);
        if (newLeadMember is null)
            return Result.Failure(
                Error.Validation(ErrorCodes.TeamNewLeadNotMember, "New lead must be a team member"));

        // Update old lead to member
        var oldLeadMember = _members.FirstOrDefault(m => m.UserId == LeadId);
        if (oldLeadMember is not null)
        {
            oldLeadMember.UpdateRole(TeamMemberRole.Member);
        }

        // Update new lead
        newLeadMember.UpdateRole(TeamMemberRole.Lead);
        LeadId = newLeadId;

        RaiseDomainEvent(new TeamLeadTransferredDomainEvent(Id.Value, requestingUserId, newLeadId));

        return Result.Success();
    }

    public Result Archive(Guid requestingUserId, bool isOrgAdmin = false)
    {
        if (Status == TeamStatus.Archived)
            return Result.Failure(
                Error.Validation(ErrorCodes.TeamAlreadyArchived, "Team is already archived"));

        // Lead or org admin/owner can archive
        if (requestingUserId != LeadId && !isOrgAdmin)
            return Result.Failure(
                Error.Forbidden(ErrorCodes.TeamInsufficientPermissions, "Only team lead or organization admin can archive the team"));

        Status = TeamStatus.Archived;

            RaiseDomainEvent(new TeamArchivedDomainEvent(Id.Value));
            RaiseDomainEvent(new TeamArchivedIntegrationEvent(Id.Value));

                return Result.Success();
            }

            public Result ArchiveForSystem()
            {
                if (Status == TeamStatus.Archived)
                    return Result.Success();

                Status = TeamStatus.Archived;

                RaiseDomainEvent(new TeamArchivedDomainEvent(Id.Value));
                RaiseDomainEvent(new TeamArchivedIntegrationEvent(Id.Value));

                return Result.Success();
            }

            public Result Unarchive(Guid requestingUserId)
            {
                if (Status != TeamStatus.Archived)
                    return Result.Failure(
                        Error.Validation(ErrorCodes.TeamNotArchived, "Team is not archived"));

                // Only lead can unarchive
                if (requestingUserId != LeadId)
                    return Result.Failure(
                        Error.Forbidden(ErrorCodes.TeamInsufficientPermissions, "Only team lead can unarchive the team"));

                Status = TeamStatus.Active;

                RaiseDomainEvent(new TeamUnarchivedDomainEvent(Id.Value));

                return Result.Success();
            }
        }
