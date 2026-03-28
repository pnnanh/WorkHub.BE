using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Queries.CheckConflict;

public sealed record CheckConflictQuery(
    Guid UserId,
    DateTime StartTime,
    DateTime EndTime
) : IQuery<Result<ConflictCheckResult>>;

public sealed record ConflictCheckResult(
    bool HasConflict,
    List<ConflictingEventDto> ConflictingEvents
);

public sealed record ConflictingEventDto(
    Guid EventId,
    string Title,
    DateTime StartTime,
    DateTime EndTime
);
