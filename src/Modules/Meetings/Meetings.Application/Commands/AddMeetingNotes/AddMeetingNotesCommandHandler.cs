using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;

namespace Meetings.Application.Commands.AddMeetingNotes;

internal sealed class AddMeetingNotesCommandHandler : ICommandHandler<AddMeetingNotesCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;

    public AddMeetingNotesCommandHandler(IMeetingRepository meetingRepository)
    {
        _meetingRepository = meetingRepository;
    }

    public async Task<Result> Handle(AddMeetingNotesCommand request, CancellationToken cancellationToken)
    {
        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
        {
            return Result.Failure(
                Error.NotFound("Meeting.NotFound", "Meeting not found"));
        }

        // Add notes to meeting (placeholder - Meeting entity might need Notes property)
        // meeting.AddNotes(request.Notes);
        // For now, just update the meeting to trigger save
        await _meetingRepository.UpdateAsync(meeting, cancellationToken);

        return Result.Success();
    }
}
