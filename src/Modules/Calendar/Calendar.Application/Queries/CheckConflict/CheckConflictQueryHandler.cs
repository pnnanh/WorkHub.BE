using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Queries.CheckConflict;

public sealed class CheckConflictQueryHandler : IQueryHandler<CheckConflictQuery, Result<ConflictCheckResult>>
{
    public Task<Result<ConflictCheckResult>> Handle(CheckConflictQuery request, CancellationToken cancellationToken)
    {
        // Placeholder implementation - would query calendar events for overlaps
        var result = new ConflictCheckResult(false, new List<ConflictingEventDto>());
        return Task.FromResult(Result<ConflictCheckResult>.Success(result));
    }
}
