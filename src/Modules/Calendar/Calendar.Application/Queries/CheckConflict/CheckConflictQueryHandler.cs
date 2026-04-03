using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Queries.CheckConflict;

public sealed class CheckConflictQueryHandler : IQueryHandler<CheckConflictQuery, Result<ConflictCheckResult>>
{
    public Task<Result<ConflictCheckResult>> Handle(CheckConflictQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result<ConflictCheckResult>.Failure(
                Error.Validation(
                    ErrorCodes.FeatureNotImplemented,
                    "Calendar conflict checks are not implemented yet")));
    }
}
