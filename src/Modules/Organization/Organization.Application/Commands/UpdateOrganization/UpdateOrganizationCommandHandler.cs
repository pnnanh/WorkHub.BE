using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Organization.Application.Commands.UpdateOrganization;

internal sealed class UpdateOrganizationCommandHandler : ICommandHandler<UpdateOrganizationCommand, Result>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IOrganizationUnitOfWork _unitOfWork;

    public UpdateOrganizationCommandHandler(
        IOrganizationRepository organizationRepository,
        IOrganizationUnitOfWork unitOfWork)
    {
        _organizationRepository = organizationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateOrganizationCommand request, 
        CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId), 
            cancellationToken);

        if (organization is null)
        {
            return Result.Failure(
                Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));
        }

        var updateResult = organization.Update(
            request.Name,
            request.Description,
            request.Industry,
            request.LogoUrl);

        if (updateResult.IsFailure)
            return updateResult;

        await _organizationRepository.UpdateAsync(organization, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
