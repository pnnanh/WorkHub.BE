using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Queries.GetAvailability;

public sealed record GetAvailabilityQuery(
    Guid UserId,
    DateTime StartDate,
    DateTime EndDate
) : IQuery<Result<List<AvailabilitySlotDto>>>;

public sealed record AvailabilitySlotDto(
    DateTime StartTime,
    DateTime EndTime,
    bool IsAvailable
);
