namespace Organization.API.Requests;

public sealed record BulkInviteMembersRequest(
    List<string> Emails,
    string Role
);
