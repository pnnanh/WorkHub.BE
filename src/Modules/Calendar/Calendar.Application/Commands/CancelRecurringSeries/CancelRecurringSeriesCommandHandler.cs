using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Calendar.Application.Commands.CancelRecurringSeries;

internal sealed class CancelRecurringSeriesCommandHandler : ICommandHandler<CancelRecurringSeriesCommand, Result>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ICalendarUnitOfWork _unitOfWork;

    public CancelRecurringSeriesCommandHandler(
        ICalendarEventRepository calendarEventRepository,
        ICurrentUserService currentUserService,
        ICalendarUnitOfWork unitOfWork)
    {
        _calendarEventRepository = calendarEventRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(CancelRecurringSeriesCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.EventId), cancellationToken);

        if (calendarEvent is null)
            return Result.Failure(Error.NotFound(ErrorCodes.CalendarEventNotFound, "Calendar event not found"));

        if (calendarEvent.CreatorId != currentUserId)
            return Result.Failure(Error.Forbidden(ErrorCodes.CalendarEventNotCreator, "Only the event creator can cancel the series"));

        var result = calendarEvent.CancelRecurringSeries();
        if (result.IsFailure)
            return result;

        await _calendarEventRepository.UpdateAsync(calendarEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
