using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Auth.Application.Queries.GetVerificationStatus;

public sealed record VerificationStatusResponse(
    bool IsVerified,
    DateTime? VerificationTokenExpiresAt);

public record GetVerificationStatusQuery(string Email) : IQuery<Result<VerificationStatusResponse>>;
