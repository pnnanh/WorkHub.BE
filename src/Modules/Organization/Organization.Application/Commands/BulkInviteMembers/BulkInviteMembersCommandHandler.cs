using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;

namespace Organization.Application.Commands.BulkInviteMembers;

internal sealed class BulkInviteMembersCommandHandler : ICommandHandler<BulkInviteMembersCommand, Result<BulkInviteResult>>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IOrganizationUnitOfWork _unitOfWork;

    public BulkInviteMembersCommandHandler(
        IOrganizationRepository organizationRepository,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider,
        IOrganizationUnitOfWork unitOfWork)
    {
        _organizationRepository = organizationRepository;
        _currentUserService = currentUserService;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<BulkInviteResult>> Handle(BulkInviteMembersCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<BulkInviteResult>.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId),
            cancellationToken);

        if (organization is null)
            return Result<BulkInviteResult>.Failure(
                Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));

        if (!organization.IsAdminOrOwner(currentUserId))
            return Result<BulkInviteResult>.Failure(
                Error.Forbidden(ErrorCodes.OrganizationNotAuthorized, "User is not authorized to invite members"));

        if (!Enum.TryParse<OrganizationMemberRole>(request.Role, true, out var role))
            return Result<BulkInviteResult>.Failure(
                Error.Validation(ErrorCodes.ValidationInvalidFormat, "Invalid organization role"));

        var distinctEmails = request.EmailAddresses
            .Select(email => email.Trim())
            .Where(email => !string.IsNullOrWhiteSpace(email))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var failedEmails = new List<string>();
        var successfulInvites = 0;

        foreach (var email in distinctEmails)
        {
            var inviteResult = organization.InviteUser(email, role, currentUserId, _dateTimeProvider.UtcNow);
            if (inviteResult.IsFailure)
            {
                failedEmails.Add(email);
                continue;
            }

            successfulInvites++;
        }

        if (successfulInvites > 0)
        {
            await _organizationRepository.UpdateAsync(organization, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var result = new BulkInviteResult(
            TotalInvited: distinctEmails.Count,
            SuccessfulInvites: successfulInvites,
            FailedInvites: failedEmails.Count,
            FailedEmails: failedEmails);

        return Result<BulkInviteResult>.Success(result);
    }
}
