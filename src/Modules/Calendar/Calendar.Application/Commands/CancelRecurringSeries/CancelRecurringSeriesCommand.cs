using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Commands.CancelRecurringSeries;

/// <summary>
/// L-6: Cancels the entire recurring series for an event.
/// </summary>
public sealed record CancelRecurringSeriesCommand(Guid EventId) : ICommand<Result>;
