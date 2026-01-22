namespace Organization.API.Requests;

public sealed record BulkInviteMembersRequest(
    List<string> EmailAddresses,
    string Role
);
