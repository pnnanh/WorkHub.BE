using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Meetings.Application.Commands.AddAgendaItem;

internal sealed class AddAgendaItemCommandHandler : ICommandHandler<AddAgendaItemCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IMeetingsUnitOfWork _unitOfWork;

    public AddAgendaItemCommandHandler(
        IMeetingRepository meetingRepository,
        IMeetingsUnitOfWork unitOfWork)
    {
        _meetingRepository = meetingRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AddAgendaItemCommand request, CancellationToken cancellationToken)
    {
        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));

        var addResult = meeting.AddAgendaItem(request.Title, request.Description, request.DurationMinutes);
        if (addResult.IsFailure)
            return addResult;

        await _meetingRepository.UpdateAsync(meeting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
