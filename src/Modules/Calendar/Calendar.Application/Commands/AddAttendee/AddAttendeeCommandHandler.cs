using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Calendar.Application.Commands.AddAttendee;

internal sealed class AddAttendeeCommandHandler : ICommandHandler<AddAttendeeCommand, Result>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICalendarUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AddAttendeeCommandHandler(
        ICalendarEventRepository calendarEventRepository,
        ICalendarUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _calendarEventRepository = calendarEventRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result> Handle(AddAttendeeCommand request, CancellationToken cancellationToken)
    {
        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.EventId),
            cancellationToken);

        if (calendarEvent is null)
            return Result.Failure(Error.NotFound(ErrorCodes.CalendarEventNotFound, "Calendar event not found"));

        var addResult = calendarEvent.AddAttendee(request.UserId, _dateTimeProvider.UtcNow);
        if (addResult.IsFailure)
            return addResult;

        await _calendarEventRepository.UpdateAsync(calendarEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
