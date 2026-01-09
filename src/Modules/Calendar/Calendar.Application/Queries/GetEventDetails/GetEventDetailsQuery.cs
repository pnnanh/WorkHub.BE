using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Calendar.Application.Queries.GetEventDetails;

public sealed record GetEventDetailsQuery(Guid EventId) : IQuery<Result<CalendarEventDetailsDto>>;
