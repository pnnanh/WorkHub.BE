using BuildingBlocks.Domain;
using BuildingBlocks.IntegrationEvents;
using BuildingBlocks.Results;
using Organization.Domain.Entities;
using Organization.Domain.Events;
using Organization.Domain.ValueObjects;
using SharedKernel.Domain.Enums;

namespace Organization.Domain.Aggregates;

public sealed class Organization : AggregateRoot<OrganizationId>
{
    private readonly List<OrganizationMember> _members = new();
    private readonly List<Invitation> _invitations = new();

    public OrganizationName Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public string? Industry { get; private set; }
    public string? LogoUrl { get; private set; }
    public OrganizationStatus Status { get; private set; }
    public IReadOnlyCollection<OrganizationMember> Members => _members.AsReadOnly();
    public IReadOnlyCollection<Invitation> Invitations => _invitations.AsReadOnly();

    private Organization() { } // EF Core

    private Organization(
        OrganizationId id,
        OrganizationName name,
        string? description,
        string? industry,
        string? logoUrl,
        Guid creatorId,
        DateTime utcNow) : base(id)
    {
        Name = name;
        Description = description;
        Industry = industry;
        LogoUrl = logoUrl;
        Status = OrganizationStatus.Active;

        // Creator becomes Owner
        var ownerId = Guid.NewGuid();
        _members.Add(new OrganizationMember(
            ownerId,
            id.Value,
            creatorId,
            OrganizationMemberRole.Owner,
            utcNow));
    }

    public static Result<Organization> Create(
        string name,
        string? description,
        string? industry,
        string? logoUrl,
        Guid creatorId,
        DateTime utcNow)
    {
        var nameResult = OrganizationName.Create(name);
        if (nameResult.IsFailure)
            return Result<Organization>.Failure(nameResult.Error);

        var id = OrganizationId.New();
        var organization = new Organization(id, nameResult.Value, description, industry, logoUrl, creatorId, utcNow);

        organization.RaiseDomainEvent(new OrganizationCreatedDomainEvent(
            id.Value,
            nameResult.Value.Value,
            creatorId));

        organization.RaiseDomainEvent(new OrganizationCreatedIntegrationEvent(
            id.Value,
            nameResult.Value.Value,
            creatorId));

        return Result<Organization>.Success(organization);
    }

    public Result Update(
        string name,
        string? description,
        string? industry,
        string? logoUrl)
    {
        if (Status == OrganizationStatus.Archived)
            return Result.Failure(
                Error.Validation(ErrorCodes.OrganizationArchived, "Cannot update archived organization"));

        var nameResult = OrganizationName.Create(name);
        if (nameResult.IsFailure)
            return Result.Failure(nameResult.Error);

        Name = nameResult.Value;
        Description = description;
        Industry = industry;
        LogoUrl = logoUrl;

        RaiseDomainEvent(new OrganizationUpdatedDomainEvent(Id.Value, name));

        return Result.Success();
    }

    public Result AddMember(Guid userId, OrganizationMemberRole role, Guid requestingUserId, DateTime utcNow)
    {
        if (Status == OrganizationStatus.Archived)
            return Result.Failure(
                Error.Validation(ErrorCodes.OrganizationArchived, "Cannot add members to archived organization"));

        // Check if requesting user has permission
        var requestingMember = _members.FirstOrDefault(m => m.UserId == requestingUserId);
        if (requestingMember is null || (requestingMember.Role != OrganizationMemberRole.Owner && requestingMember.Role != OrganizationMemberRole.Admin))
            return Result.Failure(
                Error.Forbidden(ErrorCodes.OrganizationInsufficientPermissions, "Only owners and admins can add members"));

        // Check if user is already a member
        if (_members.Any(m => m.UserId == userId))
            return Result.Failure(
                Error.Validation(ErrorCodes.OrganizationMemberAlreadyExists, "User is already a member of this organization"));

        var memberId = Guid.NewGuid();
        _members.Add(new OrganizationMember(
            memberId,
            Id.Value,
            userId,
            role,
            utcNow));

        RaiseDomainEvent(new MemberAddedDomainEvent(Id.Value, userId, role));
        RaiseDomainEvent(new MemberAddedToOrganizationIntegrationEvent(Id.Value, userId, role.ToString()));

        return Result.Success();
    }

    public Result RemoveMember(Guid userId, Guid requestingUserId)
    {
        if (Status == OrganizationStatus.Archived)
            return Result.Failure(
                Error.Validation(ErrorCodes.OrganizationArchived, "Cannot remove members from archived organization"));

        // Check if requesting user has permission
        var requestingMember = _members.FirstOrDefault(m => m.UserId == requestingUserId);
        if (requestingMember is null || (requestingMember.Role != OrganizationMemberRole.Owner && requestingMember.Role != OrganizationMemberRole.Admin))
            return Result.Failure(
                Error.Forbidden(ErrorCodes.OrganizationInsufficientPermissions, "Only owners and admins can remove members"));

        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.OrganizationMemberNotFound, "Member not found"));

        // Cannot remove the last owner
        if (member.Role == OrganizationMemberRole.Owner && _members.Count(m => m.Role == OrganizationMemberRole.Owner) == 1)
            return Result.Failure(
                Error.Validation(ErrorCodes.OrganizationLastOwner, "Cannot remove the last owner"));

        _members.Remove(member);

        RaiseDomainEvent(new MemberRemovedDomainEvent(Id.Value, userId));
        RaiseDomainEvent(new MemberRemovedFromOrganizationIntegrationEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result RemoveMemberForSystem(Guid userId)
    {
        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
            return Result.Success();

        if (member.Role == OrganizationMemberRole.Owner && _members.Count(m => m.Role == OrganizationMemberRole.Owner) == 1)
        {
            var replacementOwner = _members
                .Where(m => m.UserId != userId)
                .OrderBy(m => m.Role == OrganizationMemberRole.Admin ? 0 : 1)
                .FirstOrDefault();

            if (replacementOwner is null)
            {
                Status = OrganizationStatus.Archived;
                RaiseDomainEvent(new OrganizationArchivedDomainEvent(Id.Value));
                RaiseDomainEvent(new OrganizationArchivedIntegrationEvent(Id.Value));
            }
            else
            {
                replacementOwner.UpdateRole(OrganizationMemberRole.Owner);
            }
        }

        _members.Remove(member);

        RaiseDomainEvent(new MemberRemovedDomainEvent(Id.Value, userId));
        RaiseDomainEvent(new MemberRemovedFromOrganizationIntegrationEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result UpdateMemberRole(Guid userId, OrganizationMemberRole newRole, Guid requestingUserId)
    {
        if (Status == OrganizationStatus.Archived)
            return Result.Failure(
                Error.Validation(ErrorCodes.OrganizationArchived, "Cannot update member roles in archived organization"));

        // Only owners can update roles
        var requestingMember = _members.FirstOrDefault(m => m.UserId == requestingUserId);
        if (requestingMember is null || requestingMember.Role != OrganizationMemberRole.Owner)
            return Result.Failure(
                Error.Forbidden(ErrorCodes.OrganizationInsufficientPermissions, "Only owners can update member roles"));

        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.OrganizationMemberNotFound, "Member not found"));

        // Cannot change the role of the last owner
        if (member.Role == OrganizationMemberRole.Owner && 
            newRole != OrganizationMemberRole.Owner && 
            _members.Count(m => m.Role == OrganizationMemberRole.Owner) == 1)
            return Result.Failure(
                Error.Validation(ErrorCodes.OrganizationLastOwner, "Cannot change the role of the last owner"));

        member.UpdateRole(newRole);

        RaiseDomainEvent(new MemberRoleUpdatedDomainEvent(Id.Value, userId, newRole));

        return Result.Success();
    }

    public Result Archive(Guid requestingUserId)
    {
        if (Status == OrganizationStatus.Archived)
            return Result.Failure(
                Error.Validation(ErrorCodes.OrganizationAlreadyArchived, "Organization is already archived"));

        // Only owners can archive
        var requestingMember = _members.FirstOrDefault(m => m.UserId == requestingUserId);
        if (requestingMember is null || requestingMember.Role != OrganizationMemberRole.Owner)
            return Result.Failure(
                Error.Forbidden(ErrorCodes.OrganizationInsufficientPermissions, "Only owners can archive the organization"));

        Status = OrganizationStatus.Archived;

        RaiseDomainEvent(new OrganizationArchivedDomainEvent(Id.Value));
        RaiseDomainEvent(new OrganizationArchivedIntegrationEvent(Id.Value));

        return Result.Success();
    }

    public Result TransferOwnership(Guid newOwnerId, Guid requestingUserId)
    {
        // Only current owner can transfer
        var currentOwner = _members.FirstOrDefault(m => m.UserId == requestingUserId);
        if (currentOwner is null || currentOwner.Role != OrganizationMemberRole.Owner)
            return Result.Failure(
                Error.Forbidden(ErrorCodes.OrganizationNotOwner, "Only the organization owner can transfer ownership"));

        // New owner must be an active member
        var newOwner = _members.FirstOrDefault(m => m.UserId == newOwnerId);
        if (newOwner is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.OrganizationMemberNotFound, "New owner must be an active member"));

        // Cannot transfer to self
        if (newOwnerId == requestingUserId)
            return Result.Failure(
                Error.Validation(ErrorCodes.OrganizationSelfTransfer, "Cannot transfer ownership to yourself"));

        // Cannot transfer if organization is archived
        if (Status == OrganizationStatus.Archived)
            return Result.Failure(
                Error.Validation(ErrorCodes.OrganizationArchived, "Cannot transfer ownership of archived organization"));

        currentOwner.UpdateRole(OrganizationMemberRole.Admin);
        newOwner.UpdateRole(OrganizationMemberRole.Owner);

        RaiseDomainEvent(new OwnershipTransferredDomainEvent(Id.Value, requestingUserId, newOwnerId));

        return Result.Success();
    }

    public bool IsAdminOrOwner(Guid userId)
    {
        var member = _members.FirstOrDefault(m => m.UserId == userId);
        return member is not null && 
               (member.Role == OrganizationMemberRole.Owner || member.Role == OrganizationMemberRole.Admin);
    }

    public Result CancelInvitation(Guid invitationId)
    {
        if (invitationId == Guid.Empty)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationInvalid, "Invalid invitation ID"));

        var invitation = _invitations.FirstOrDefault(i => i.Id == invitationId);
        if (invitation is null)
            return Result.Failure(Error.NotFound(ErrorCodes.InvitationNotFound, "Invitation not found"));

        var result = invitation.Cancel();
        if (result.IsFailure)
            return result;

        RaiseDomainEvent(new InvitationCancelledDomainEvent(Id.Value, invitationId));
        return Result.Success();
    }

    public Result ResendInvitation(Guid invitationId, DateTime utcNow)
    {
        if (invitationId == Guid.Empty)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationInvalid, "Invalid invitation ID"));

        var invitation = _invitations.FirstOrDefault(i => i.Id == invitationId);
        if (invitation is null)
            return Result.Failure(Error.NotFound(ErrorCodes.InvitationNotFound, "Invitation not found"));

        var newExpiresAt = utcNow.AddDays(7);
        var result = invitation.Resend(newExpiresAt);
        if (result.IsFailure)
            return result;

        RaiseDomainEvent(new InvitationResentDomainEvent(Id.Value, invitationId));
        return Result.Success();
    }

    public Result AcceptInvitation(Guid invitationId)
    {
        if (invitationId == Guid.Empty)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationInvalid, "Invalid invitation ID"));

        var invitation = _invitations.FirstOrDefault(i => i.Id == invitationId);
        if (invitation is null)
            return Result.Failure(Error.NotFound(ErrorCodes.InvitationNotFound, "Invitation not found"));

        var result = invitation.Accept();
        if (result.IsFailure)
            return result;

        RaiseDomainEvent(new InvitationAcceptedDomainEvent(Id.Value, invitationId, invitation.Email));
        return Result.Success();
    }

    public Result DeclineInvitation(Guid invitationId)
    {
        if (invitationId == Guid.Empty)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationInvalid, "Invalid invitation ID"));

        var invitation = _invitations.FirstOrDefault(i => i.Id == invitationId);
        if (invitation is null)
            return Result.Failure(Error.NotFound(ErrorCodes.InvitationNotFound, "Invitation not found"));

        var result = invitation.Decline();
        if (result.IsFailure)
            return result;

        RaiseDomainEvent(new InvitationDeclinedDomainEvent(Id.Value, invitationId, invitation.Email));
        return Result.Success();
    }

    public Result<Guid> InviteUser(
        string email,
        OrganizationMemberRole role,
        Guid invitedByUserId,
        DateTime utcNow)
    {
        if (Status == OrganizationStatus.Archived)
            return Result<Guid>.Failure(
                Error.Validation(ErrorCodes.OrganizationArchived, "Cannot invite members to an archived organization"));

        var requestingMember = _members.FirstOrDefault(m => m.UserId == invitedByUserId);
        if (requestingMember is null || (requestingMember.Role != OrganizationMemberRole.Owner && requestingMember.Role != OrganizationMemberRole.Admin))
            return Result<Guid>.Failure(
                Error.Forbidden(ErrorCodes.OrganizationInsufficientPermissions, "Only owners and admins can invite members"));

        var normalizedEmail = email.Trim().ToLowerInvariant();

        // Cannot invite existing members (matched by email)
        if (_members.Any(m => false)) // Email not stored on member; pre-check done in handler via Users service
        {
            /* no-op: real duplicate check done at handler level via Users integration service */
        }

        // Cannot have duplicate pending invitation for same email
        if (_invitations.Any(i => i.Email == normalizedEmail && i.IsPending()))
            return Result<Guid>.Failure(
                Error.Validation(ErrorCodes.InvitationAlreadyProcessed, "A pending invitation already exists for this email"));

        var invitationId = Guid.NewGuid();
        var expiresAt = utcNow.AddDays(7);
        var invitation = new Invitation(invitationId, Id.Value, normalizedEmail, invitedByUserId, role, expiresAt);
        _invitations.Add(invitation);

        RaiseDomainEvent(new InvitationCreatedDomainEvent(
            Id.Value,
            invitationId,
            normalizedEmail,
            role,
            invitedByUserId,
            expiresAt));

        return Result<Guid>.Success(invitationId);
    }
}
