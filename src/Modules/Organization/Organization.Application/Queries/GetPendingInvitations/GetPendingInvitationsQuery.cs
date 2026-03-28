using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Organization.Application.Queries.GetPendingInvitations;

public sealed record GetPendingInvitationsQuery(
    Guid OrganizationId,
    int PageNumber,
    int PageSize) : IQuery<Result<PendingInvitationsResult>>;

public sealed record PendingInvitationsResult(
    List<InvitationDto> Invitations,
    int TotalCount,
    int PageNumber,
    int PageSize
);

public sealed record InvitationDto(
    Guid Id,
    string Email,
    string Role,
    DateTime InvitedAt,
    DateTime ExpiresAt,
    Guid InvitedBy,
    string? InvitedByName
);
