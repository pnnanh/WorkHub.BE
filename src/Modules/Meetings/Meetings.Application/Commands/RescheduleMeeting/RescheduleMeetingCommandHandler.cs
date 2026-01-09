using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Meetings.Application.Commands.RescheduleMeeting;

internal sealed class RescheduleMeetingCommandHandler : ICommandHandler<RescheduleMeetingCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RescheduleMeetingCommandHandler(
        IMeetingRepository meetingRepository,
        IUnitOfWork unitOfWork)
    {
        _meetingRepository = meetingRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(RescheduleMeetingCommand request, CancellationToken cancellationToken)
    {
        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result.Failure(Error.NotFound("Meeting.NotFound", "Meeting not found"));

        var rescheduleResult = meeting.Reschedule(request.NewStartTime, request.NewEndTime);
        if (rescheduleResult.IsFailure)
            return rescheduleResult;

        await _meetingRepository.UpdateAsync(meeting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
