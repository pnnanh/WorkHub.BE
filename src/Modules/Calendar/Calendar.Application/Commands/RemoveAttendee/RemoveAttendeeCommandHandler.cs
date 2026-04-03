using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Calendar.Application.Commands.RemoveAttendee;

internal sealed class RemoveAttendeeCommandHandler : ICommandHandler<RemoveAttendeeCommand, Result>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ICalendarUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public RemoveAttendeeCommandHandler(
        ICalendarEventRepository calendarEventRepository,
        ICurrentUserService currentUserService,
        ICalendarUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _calendarEventRepository = calendarEventRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result> Handle(RemoveAttendeeCommand request, CancellationToken cancellationToken)
    {
        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.EventId),
            cancellationToken);

        if (calendarEvent is null)
            return Result.Failure(Error.NotFound(ErrorCodes.CalendarEventNotFound, "Calendar event not found"));

        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        // Only creator can remove attendees
        if (calendarEvent.CreatorId != currentUserId)
            return Result.Failure(
                Error.Forbidden(ErrorCodes.CalendarEventNotCreator, "Only the event creator can remove attendees"));

        var removeResult = calendarEvent.RemoveAttendee(request.UserId, _dateTimeProvider.UtcNow);
        if (removeResult.IsFailure)
            return removeResult;

        await _calendarEventRepository.UpdateAsync(calendarEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
