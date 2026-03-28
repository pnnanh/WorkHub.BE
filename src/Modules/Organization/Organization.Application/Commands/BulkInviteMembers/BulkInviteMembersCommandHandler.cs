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
                Error.NotFound("Organization.NotFound", "Organization not found"));
        }

        var successfulInvites = 0;
        var failedEmails = new List<string>();

        foreach (var email in request.EmailAddresses)
        {
            try
            {
                // Validate email format
                if (!IsValidEmail(email))
                {
                    failedEmails.Add(email);
                    continue;
                }

                // In a real implementation, you would:
                // 1. Check if user already exists
                // 2. Create invitation record
                // 3. Send invitation email
                // For now, just count as successful
                successfulInvites++;
            }
            catch
            {
                failedEmails.Add(email);
            }
        }

        var result = new BulkInviteResult(
            request.EmailAddresses.Count,
            successfulInvites,
            failedEmails.Count,
            failedEmails
        );

        return Result<BulkInviteResult>.Success(result);
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }
}
