using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Calendar.Application.Commands.AddAttendee;

internal sealed class AddAttendeeCommandHandler : ICommandHandler<AddAttendeeCommand, Result>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AddAttendeeCommandHandler(
        ICalendarEventRepository calendarEventRepository,
        IUnitOfWork unitOfWork)
    {
        _calendarEventRepository = calendarEventRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AddAttendeeCommand request, CancellationToken cancellationToken)
    {
        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.EventId),
            cancellationToken);

        if (calendarEvent is null)
            return Result.Failure(Error.NotFound("CalendarEvent.NotFound", "Calendar event not found"));

        var addResult = calendarEvent.AddAttendee(request.UserId);
        if (addResult.IsFailure)
            return addResult;

        await _calendarEventRepository.UpdateAsync(calendarEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
