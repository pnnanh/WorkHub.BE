using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Meetings.Application.Commands.AddAttendee;

internal sealed class AddAttendeeCommandHandler : ICommandHandler<AddAttendeeCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMeetingsUnitOfWork _unitOfWork;

    public AddAttendeeCommandHandler(
        IMeetingRepository meetingRepository,
        ICurrentUserService currentUserService,
        IMeetingsUnitOfWork unitOfWork)
    {
        _meetingRepository = meetingRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AddAttendeeCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));

        if (meeting.OrganizerId != currentUserId)
            return Result.Failure(Error.Forbidden(ErrorCodes.MeetingNotOrganizer, "Only organizer can add attendees"));

        var addResult = meeting.AddAttendee(request.UserId, request.IsRequired);
        if (addResult.IsFailure)
            return addResult;

        await _meetingRepository.UpdateAsync(meeting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
