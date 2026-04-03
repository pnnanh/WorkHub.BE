using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;

namespace Organization.Application.Commands.BulkInviteMembers;

internal sealed class BulkInviteMembersCommandHandler : ICommandHandler<BulkInviteMembersCommand, Result<BulkInviteResult>>
{
    private readonly IOrganizationRepository _organizationRepository;

    public BulkInviteMembersCommandHandler(IOrganizationRepository organizationRepository)
    {
        _organizationRepository = organizationRepository;
    }

    public async Task<Result<BulkInviteResult>> Handle(BulkInviteMembersCommand request, CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId),
            cancellationToken);

        if (organization is null)
        {
            return Result<BulkInviteResult>.Failure(
                Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));
        }

        return Result<BulkInviteResult>.Failure(
            Error.Validation(
                ErrorCodes.FeatureNotImplemented,
                "Bulk member invitations are not implemented yet"));
    }
}
