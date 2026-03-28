using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Organization.Application.Commands.BulkInviteMembers;

public sealed record BulkInviteMembersCommand(
    Guid OrganizationId,
    List<string> EmailAddresses,
    string Role
) : ICommand<Result<BulkInviteResult>>;

public sealed record BulkInviteResult(
    int TotalInvited,
    int SuccessfulInvites,
    int FailedInvites,
    List<string> FailedEmails
);
