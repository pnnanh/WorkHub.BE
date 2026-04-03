using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Queries.GetAvailability;

public sealed class GetAvailabilityQueryHandler : IQueryHandler<GetAvailabilityQuery, Result<List<AvailabilitySlotDto>>>
{
    public Task<Result<List<AvailabilitySlotDto>>> Handle(GetAvailabilityQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result<List<AvailabilitySlotDto>>.Failure(
                Error.Validation(
                    ErrorCodes.FeatureNotImplemented,
                    "Availability calculation is not implemented yet")));
    }
}
