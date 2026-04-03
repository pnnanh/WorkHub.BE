using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Meetings.Application.Commands.UpdateMinutes;

internal sealed class UpdateMinutesCommandHandler : ICommandHandler<UpdateMinutesCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMeetingsUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UpdateMinutesCommandHandler(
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

    public async Task<Result> Handle(UpdateMinutesCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));

        var updateResult = meeting.UpdateMinutes(currentUserId, request.Content, _dateTimeProvider.UtcNow);
        if (updateResult.IsFailure)
            return updateResult;

        await _meetingRepository.UpdateAsync(meeting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
