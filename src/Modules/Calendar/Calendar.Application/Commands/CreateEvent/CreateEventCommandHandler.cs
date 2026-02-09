using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Calendar.Domain.Repositories;
using Calendar.Domain.ValueObjects;
using SharedKernel.Interfaces;
using CalendarEventAggregate = Calendar.Domain.Aggregates.CalendarEvent;

namespace Calendar.Application.Commands.CreateEvent;

internal sealed class CreateEventCommandHandler : ICommandHandler<CreateEventCommand, Result<Guid>>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public CreateEventCommandHandler(
        ICalendarEventRepository calendarEventRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _calendarEventRepository = calendarEventRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(CreateEventCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        // Check for overlapping events
        var timeRange = DateTimeRange.Create(request.StartTime, request.EndTime);
        if (timeRange.IsFailure)
            return Result<Guid>.Failure(timeRange.Error);

        var hasOverlap = await _calendarEventRepository.HasOverlapAsync(
            currentUserId,
            timeRange.Value,
            null,
            cancellationToken);

        if (hasOverlap)
        {
            return Result<Guid>.Failure(
                Error.Validation("CalendarEvent.Overlap", "Event overlaps with an existing event"));
        }

        var parameters = new CreateCalendarEventParams(
            CreatorId: currentUserId,
            Title: request.Title,
            StartTime: request.StartTime,
            EndTime: request.EndTime,
            EventType: request.EventType,
            Description: request.Description,
            Location: request.Location,
            IsAllDay: request.IsAllDay,
            AttendeeIds: request.AttendeeIds);

        var eventResult = CalendarEventAggregate.Create(parameters);

        if (eventResult.IsFailure)
            return Result<Guid>.Failure(eventResult.Error);

        await _calendarEventRepository.AddAsync(eventResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(eventResult.Value.Id.Value);
    }
}
