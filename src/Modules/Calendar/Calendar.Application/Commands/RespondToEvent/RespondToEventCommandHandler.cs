using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Interfaces;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;

namespace Calendar.Application.Commands.RespondToEvent;

internal sealed class RespondToEventCommandHandler : ICommandHandler<RespondToEventCommand, Result>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public RespondToEventCommandHandler(
        ICalendarEventRepository calendarEventRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _calendarEventRepository = calendarEventRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(RespondToEventCommand request, CancellationToken cancellationToken)
    {
        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.CalendarEventId),
            cancellationToken);

        if (calendarEvent is null)
            return Result.Failure(Error.NotFound("CalendarEvent.NotFound", "Calendar event not found"));

        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var result = calendarEvent.RespondToEvent(currentUserId, request.Response);
        if (result.IsFailure)
            return result;

        await _calendarEventRepository.UpdateAsync(calendarEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
