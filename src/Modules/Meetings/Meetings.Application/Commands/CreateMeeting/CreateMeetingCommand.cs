using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Commands.CreateMeeting;

public sealed record CreateMeetingCommand(
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    Guid? OrganizationId,
    Guid? TeamId,
    string? Location,
    string? MeetingUrl,
    List<Guid>? AttendeeIds,
    bool RequiredAttendees) : ICommand<Result<Guid>>, IRequiresOrganizationContext;
