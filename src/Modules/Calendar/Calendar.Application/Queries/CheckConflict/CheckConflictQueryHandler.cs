using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Repositories;
using Calendar.Domain.ValueObjects;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Calendar.Application.Queries.CheckConflict;

internal sealed class CheckConflictQueryHandler : IQueryHandler<CheckConflictQuery, Result<ConflictCheckResult>>
{
    private readonly ICalendarEventRepository _repository;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ICurrentUserService _currentUserService;

    public CheckConflictQueryHandler(
        ICalendarEventRepository repository,
        IDateTimeProvider dateTimeProvider,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _dateTimeProvider = dateTimeProvider;
        _currentUserService = currentUserService;
    }

    public async Task<Result<ConflictCheckResult>> Handle(
        CheckConflictQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<ConflictCheckResult>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        if (request.UserId != currentUserId)
            return Result<ConflictCheckResult>.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "You can only check conflicts for your own calendar"));

        // Validate time range input (no buffer needed for read-only conflict checks)
        if (request.EndTime <= request.StartTime)
            return Result<ConflictCheckResult>.Failure(
                Error.Validation(ErrorCodes.DateTimeRangeInvalidRange, "End time must be after start time"));

        // Use repository-level overlap check which uses DB index efficiently
        // Interval overlap condition: A.start < B.end AND A.end > B.start
        var overlappingEvents = await _repository.GetOverlappingEventsAsync(
            request.UserId,
            // Create range directly to bypass utcNow validation (this is a read query, not a future-event creation)
            DateTimeRange.CreateForRead(request.StartTime, request.EndTime),
            cancellationToken);

        var conflictingDtos = overlappingEvents
            .Select(e => new ConflictingEventDto(
                e.Id.Value,
                e.Title.Value,
                e.TimeRange.StartTime,
                e.TimeRange.EndTime))
            .ToList();

        return Result<ConflictCheckResult>.Success(
            new ConflictCheckResult(conflictingDtos.Count > 0, conflictingDtos));
    }
}
