using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Meetings.Domain.Repositories;
using SharedKernel.Interfaces;
using MeetingAggregate = Meetings.Domain.Aggregates.Meeting;

namespace Meetings.Application.Commands.CreateMeeting;

internal sealed class CreateMeetingCommandHandler : ICommandHandler<CreateMeetingCommand, Result<Guid>>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public CreateMeetingCommandHandler(
        IMeetingRepository meetingRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _meetingRepository = meetingRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(CreateMeetingCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var meetingResult = MeetingAggregate.Create(
            currentUserId,
            request.Title,
            request.Description,
            request.StartTime,
            request.EndTime,
            request.Location,
            request.MeetingUrl,
            request.AttendeeIds,
            request.RequiredAttendees);

        if (meetingResult.IsFailure)
            return Result<Guid>.Failure(meetingResult.Error);

        await _meetingRepository.AddAsync(meetingResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(meetingResult.Value.Id.Value);
    }
}
