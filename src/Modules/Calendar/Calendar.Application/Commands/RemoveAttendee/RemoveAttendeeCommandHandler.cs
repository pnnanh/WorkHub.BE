using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Calendar.Application.Commands.RemoveAttendee;

internal sealed class RemoveAttendeeCommandHandler : ICommandHandler<RemoveAttendeeCommand, Result>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public RemoveAttendeeCommandHandler(
        ICalendarEventRepository calendarEventRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _calendarEventRepository = calendarEventRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(RemoveAttendeeCommand request, CancellationToken cancellationToken)
    {
        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.EventId),
            cancellationToken);

        if (calendarEvent is null)
            return Result.Failure(Error.NotFound("CalendarEvent.NotFound", "Calendar event not found"));

        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        // Only creator can remove attendees
        if (calendarEvent.CreatorId != currentUserId)
            return Result.Failure(
                Error.Forbidden("CalendarEvent.NotCreator", "Only the event creator can remove attendees"));

        var removeResult = calendarEvent.RemoveAttendee(request.UserId);
        if (removeResult.IsFailure)
            return removeResult;

        await _calendarEventRepository.UpdateAsync(calendarEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
