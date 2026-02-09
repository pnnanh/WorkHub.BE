using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Calendar.Domain.Repositories;
using Calendar.Domain.ValueObjects;
using SharedKernel.Interfaces;
using CalendarEventAggregate = Calendar.Domain.Aggregates.CalendarEvent;

namespace Calendar.Application.Commands.MarkLeave;

internal sealed class MarkLeaveCommandHandler : ICommandHandler<MarkLeaveCommand, Result<Guid>>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public MarkLeaveCommandHandler(
        ICalendarEventRepository calendarEventRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _calendarEventRepository = calendarEventRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(MarkLeaveCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        // Create all-day leave event
        var startOfDay = request.StartDate.Date;
        var endOfDay = request.EndDate.Date.AddDays(1).AddSeconds(-1);

        var parameters = new CreateCalendarEventParams(
            CreatorId: currentUserId,
            Title: $"{request.LeaveType} Leave",
            StartTime: startOfDay,
            EndTime: endOfDay,
            EventType: SharedKernel.Domain.Enums.EventType.Leave,
            Description: $"Leave from {request.StartDate:yyyy-MM-dd} to {request.EndDate:yyyy-MM-dd}",
            Location: null,
            IsAllDay: true,
            AttendeeIds: null);

        var eventResult = CalendarEventAggregate.Create(parameters);

        if (eventResult.IsFailure)
            return Result<Guid>.Failure(eventResult.Error);

        var leaveEvent = eventResult.Value;

        // Domain event LeaveMarkedDomainEvent should be raised within domain aggregate
        await _calendarEventRepository.AddAsync(leaveEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(leaveEvent.Id.Value);
    }
}
