using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Meetings.Application.Commands.AddMeetingNotes;

public sealed record AddMeetingNotesCommand(
    Guid MeetingId,
    string Notes
) : ICommand<Result>;
