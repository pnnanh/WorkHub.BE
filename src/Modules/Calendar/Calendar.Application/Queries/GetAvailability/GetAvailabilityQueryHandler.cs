using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Queries.GetAvailability;

public sealed class GetAvailabilityQueryHandler : IQueryHandler<GetAvailabilityQuery, Result<List<AvailabilitySlotDto>>>
{
    public Task<Result<List<AvailabilitySlotDto>>> Handle(GetAvailabilityQuery request, CancellationToken cancellationToken)
    {
        // Placeholder implementation - would calculate free slots
        var result = new List<AvailabilitySlotDto>();
        return Task.FromResult(Result<List<AvailabilitySlotDto>>.Success(result));
    }
}
