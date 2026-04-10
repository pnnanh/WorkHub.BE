using BuildingBlocks.Domain;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Organization.Domain.Entities;

public enum InvitationStatus
{
    Pending = 1,
    Accepted = 2,
    Declined = 3,
    Cancelled = 4,
    Expired = 5
}

public sealed class Invitation : Entity<Guid>
{
    public Guid OrganizationId { get; private set; }
    public string Email { get; private set; } = null!;
    public Guid InvitedByUserId { get; private set; }
    public OrganizationMemberRole Role { get; private set; }
    public InvitationStatus Status { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public int ResendCount { get; private set; }

    private Invitation() { } // EF Core

    internal Invitation(
        Guid id,
        Guid organizationId,
        string email,
        Guid invitedByUserId,
        OrganizationMemberRole role,
        DateTime expiresAt) : base(id)
    {
        OrganizationId = organizationId;
        Email = email.Trim().ToLowerInvariant();
        InvitedByUserId = invitedByUserId;
        Role = role;
        Status = InvitationStatus.Pending;
        ExpiresAt = expiresAt;
        ResendCount = 0;
    }

    internal bool IsPending() => Status == InvitationStatus.Pending && DateTime.UtcNow <= ExpiresAt;

    internal Result Cancel()
    {
        if (Status == InvitationStatus.Cancelled)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationNotPending, "Invitation is already cancelled"));

        if (Status != InvitationStatus.Pending)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationAlreadyProcessed, "Invitation has already been processed"));

        Status = InvitationStatus.Cancelled;
        return Result.Success();
    }

    internal Result Resend(DateTime newExpiresAt)
    {
        if (Status == InvitationStatus.Cancelled)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationCancelled, "Cannot resend a cancelled invitation"));

        if (Status != InvitationStatus.Pending)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationAlreadyProcessed, "Invitation has already been processed"));

        ExpiresAt = newExpiresAt;
        ResendCount++;
        return Result.Success();
    }

    internal Result Accept()
    {
        if (Status == InvitationStatus.Cancelled)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationCancelled, "Invitation has been cancelled"));

        if (Status == InvitationStatus.Expired || DateTime.UtcNow > ExpiresAt)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationExpired, "Invitation has expired"));

        if (Status != InvitationStatus.Pending)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationAlreadyProcessed, "Invitation has already been processed"));

        Status = InvitationStatus.Accepted;
        return Result.Success();
    }

    internal Result Decline()
    {
        if (Status == InvitationStatus.Cancelled)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationCancelled, "Invitation has been cancelled"));

        if (Status == InvitationStatus.Expired || DateTime.UtcNow > ExpiresAt)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationExpired, "Invitation has expired"));

        if (Status != InvitationStatus.Pending)
            return Result.Failure(Error.Validation(ErrorCodes.InvitationAlreadyProcessed, "Invitation has already been processed"));

        Status = InvitationStatus.Declined;
        return Result.Success();
    }
}
