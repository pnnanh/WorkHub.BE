using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;

namespace Meetings.Application.Commands.DeleteAgendaItem;

internal sealed class DeleteAgendaItemCommandHandler : ICommandHandler<DeleteAgendaItemCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IMeetingsUnitOfWork _unitOfWork;

    public DeleteAgendaItemCommandHandler(
        IMeetingRepository meetingRepository,
        IMeetingsUnitOfWork unitOfWork)
    {
        _meetingRepository = meetingRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeleteAgendaItemCommand request, CancellationToken cancellationToken)
    {
        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));

        var result = meeting.DeleteAgendaItem(request.AgendaItemId);
        if (result.IsFailure)
            return result;

        await _meetingRepository.UpdateAsync(meeting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
