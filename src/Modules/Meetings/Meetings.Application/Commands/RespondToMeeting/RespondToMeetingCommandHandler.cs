using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;

namespace Meetings.Application.Commands.RespondToMeeting;

internal sealed class RespondToMeetingCommandHandler : ICommandHandler<RespondToMeetingCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMeetingsUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public RespondToMeetingCommandHandler(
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

    public async Task<Result> Handle(RespondToMeetingCommand request, CancellationToken cancellationToken)
    {
        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));

        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var result = meeting.RespondToMeeting(currentUserId, request.Response, _dateTimeProvider.UtcNow);
        if (result.IsFailure)
            return result;

        await _meetingRepository.UpdateAsync(meeting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
