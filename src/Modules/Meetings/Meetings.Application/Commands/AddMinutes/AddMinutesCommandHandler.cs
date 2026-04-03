using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Meetings.Application.Commands.AddMinutes;

internal sealed class AddMinutesCommandHandler : ICommandHandler<AddMinutesCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IMeetingsUnitOfWork _unitOfWork;

    public AddMinutesCommandHandler(
        IMeetingRepository meetingRepository,
        IMeetingsUnitOfWork unitOfWork)
    {
        _meetingRepository = meetingRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AddMinutesCommand request, CancellationToken cancellationToken)
    {
        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));

        var actionItems = request.ActionItems?
            .Select(a => (a.Description, a.AssignedToId, a.DueDate))
            .ToList();

        var addResult = meeting.AddMinutes(request.Content, actionItems);
        if (addResult.IsFailure)
            return addResult;

        await _meetingRepository.UpdateAsync(meeting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
