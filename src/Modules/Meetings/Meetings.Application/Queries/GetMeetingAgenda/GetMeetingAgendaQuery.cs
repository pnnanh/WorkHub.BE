using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Queries.GetMeetingAgenda;

public sealed record GetMeetingAgendaQuery(Guid MeetingId) : IQuery<Result<List<AgendaItemDto>>>;

public sealed record AgendaItemDto(
    Guid Id,
    string Title,
    string? Description,
    int DurationMinutes,
    int Order,
    DateTime CreatedAt
);
