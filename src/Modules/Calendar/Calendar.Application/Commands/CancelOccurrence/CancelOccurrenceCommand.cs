using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Commands.CancelOccurrence;

/// <summary>
/// L-6: Cancels a single occurrence of a recurring event.
/// </summary>
public sealed record CancelOccurrenceCommand(
    Guid EventId,
    DateTime OccurrenceStartUtc) : ICommand<Result>;
