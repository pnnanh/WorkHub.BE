using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Meetings.Application.Commands.RescheduleMeeting;

internal sealed class RescheduleMeetingCommandHandler : ICommandHandler<RescheduleMeetingCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IMeetingsUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public RescheduleMeetingCommandHandler(
        IMeetingRepository meetingRepository,
        IMeetingsUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _meetingRepository = meetingRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result> Handle(RescheduleMeetingCommand request, CancellationToken cancellationToken)
    {
        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));

        var rescheduleResult = meeting.Reschedule(request.NewStartTime, request.NewEndTime, _dateTimeProvider.UtcNow);
        if (rescheduleResult.IsFailure)
            return rescheduleResult;

        await _meetingRepository.UpdateAsync(meeting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
