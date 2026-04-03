using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Calendar.Application.Commands.UpdateEvent;

internal sealed class UpdateEventCommandHandler : ICommandHandler<UpdateEventCommand, Result>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICalendarUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UpdateEventCommandHandler(
        ICalendarEventRepository calendarEventRepository,
        ICalendarUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _calendarEventRepository = calendarEventRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result> Handle(UpdateEventCommand request, CancellationToken cancellationToken)
    {
        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.EventId),
            cancellationToken);

        if (calendarEvent is null)
            return Result.Failure(Error.NotFound(ErrorCodes.CalendarEventNotFound, "Calendar event not found"));

        // Check for overlaps with updated time
        var timeRange = Calendar.Domain.ValueObjects.DateTimeRange.Create(request.StartTime, request.EndTime, _dateTimeProvider.UtcNow);
        if (timeRange.IsFailure)
            return timeRange.Error;

        var hasOverlap = await _calendarEventRepository.HasOverlapAsync(
            calendarEvent.CreatorId,
            timeRange.Value,
            request.EventId,
            cancellationToken);

        if (hasOverlap)
        {
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventOverlap, "Updated event overlaps with an existing event"));
        }

        var updateResult = calendarEvent.Update(
            request.Title,
            request.Description,
            request.StartTime,
            request.EndTime,
            request.Location,
            request.IsAllDay,
            _dateTimeProvider.UtcNow);

        if (updateResult.IsFailure)
            return updateResult;

        await _calendarEventRepository.UpdateAsync(calendarEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
