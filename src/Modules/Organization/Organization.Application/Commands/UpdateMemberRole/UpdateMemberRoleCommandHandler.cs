using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Organization.Application.Commands.UpdateMemberRole;

internal sealed class UpdateMemberRoleCommandHandler : ICommandHandler<UpdateMemberRoleCommand, Result>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateMemberRoleCommandHandler(
        IOrganizationRepository organizationRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _organizationRepository = organizationRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdateMemberRoleCommand request, CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId), 
            cancellationToken);

        if (organization is null)
            return Result.Failure(Error.NotFound("Organization.NotFound", "Organization not found"));

        var currentUserId = _currentUserService.UserId 
            ?? throw new InvalidOperationException("User must be authenticated");

        var updateResult = organization.UpdateMemberRole(request.UserId, request.NewRole, currentUserId);
        if (updateResult.IsFailure)
            return updateResult;

        await _organizationRepository.UpdateAsync(organization, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
