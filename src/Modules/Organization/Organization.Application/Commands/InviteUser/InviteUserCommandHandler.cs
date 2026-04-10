using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Organization.Application.Commands.InviteUser;

internal sealed class InviteUserCommandHandler : ICommandHandler<InviteUserCommand, Result<Guid>>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IOrganizationUnitOfWork _unitOfWork;

    public InviteUserCommandHandler(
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

    public async Task<Result<Guid>> Handle(InviteUserCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<Guid>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId),
            cancellationToken);

        if (organization is null)
            return Result<Guid>.Failure(Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));

        var inviteResult = organization.InviteUser(
            request.Email,
            request.Role,
            currentUserId,
            _dateTimeProvider.UtcNow);

        if (inviteResult.IsFailure)
            return inviteResult;

        await _organizationRepository.UpdateAsync(organization, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(inviteResult.Value);
    }
}
