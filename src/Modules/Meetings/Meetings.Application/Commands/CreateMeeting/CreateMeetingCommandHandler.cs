using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Repositories;
using Meetings.Domain.ValueObjects;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using MeetingAggregate = Meetings.Domain.Aggregates.Meeting;

namespace Meetings.Application.Commands.CreateMeeting;

internal sealed class CreateMeetingCommandHandler : ICommandHandler<CreateMeetingCommand, Result<Guid>>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMeetingsUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CreateMeetingCommandHandler(
        IMeetingRepository meetingRepository,
        ICurrentUserService currentUserService,
        IMeetingsUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _meetingRepository = meetingRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<Guid>> Handle(CreateMeetingCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<Guid>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var parameters = new CreateMeetingParams(
            OrganizerId: currentUserId,
            Title: request.Title,
            StartTime: request.StartTime,
            EndTime: request.EndTime,
            Description: request.Description,
            Location: request.Location,
            MeetingUrl: request.MeetingUrl,
            AttendeeIds: request.AttendeeIds,
            RequiredAttendees: request.RequiredAttendees);

        var meetingResult = MeetingAggregate.Create(parameters, _dateTimeProvider.UtcNow);

        if (meetingResult.IsFailure)
            return Result<Guid>.Failure(meetingResult.Error);

        await _meetingRepository.AddAsync(meetingResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(meetingResult.Value.Id.Value);
    }
}
