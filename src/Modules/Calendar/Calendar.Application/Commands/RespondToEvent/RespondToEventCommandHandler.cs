using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;

namespace Calendar.Application.Commands.RespondToEvent;

internal sealed class RespondToEventCommandHandler : ICommandHandler<RespondToEventCommand, Result>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ICalendarUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public RespondToEventCommandHandler(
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

    public async Task<Result> Handle(RespondToEventCommand request, CancellationToken cancellationToken)
    {
        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.CalendarEventId),
            cancellationToken);

        if (calendarEvent is null)
            return Result.Failure(Error.NotFound(ErrorCodes.CalendarEventNotFound, "Calendar event not found"));

        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var result = calendarEvent.RespondToEvent(currentUserId, request.Response, _dateTimeProvider.UtcNow);
        if (result.IsFailure)
            return result;

        await _calendarEventRepository.UpdateAsync(calendarEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
