using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;

namespace Meetings.Application.Commands.UpdateAgendaItem;

internal sealed class UpdateAgendaItemCommandHandler : ICommandHandler<UpdateAgendaItemCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMeetingsUnitOfWork _unitOfWork;

    public UpdateAgendaItemCommandHandler(
        IMeetingRepository meetingRepository,
        ICurrentUserService currentUserService,
        IMeetingsUnitOfWork unitOfWork)
    {
        _meetingRepository = meetingRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdateAgendaItemCommand request, CancellationToken cancellationToken)
    {
        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));

        var result = meeting.UpdateAgendaItem(request.AgendaItemId, request.Title, request.Description, request.DurationMinutes);
        if (result.IsFailure)
            return result;

        await _meetingRepository.UpdateAsync(meeting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
