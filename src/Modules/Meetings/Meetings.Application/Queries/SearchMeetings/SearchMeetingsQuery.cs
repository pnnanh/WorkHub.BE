using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using MeetingStatusEnum = SharedKernel.Domain.Enums.MeetingStatus;

namespace Meetings.Application.Queries.SearchMeetings;

public sealed record SearchMeetingsQuery(
    Guid OrganizationId,
    Guid? TeamId,
    MeetingStatusEnum? Status,
    DateTime? StartDateFrom,
    DateTime? StartDateTo,
    string? SearchTerm,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<Result<SearchMeetingsResponse>>;

public sealed record SearchMeetingsResponse(
    List<MeetingSearchResultDto> Meetings,
    int TotalCount,
    int PageNumber,
    int PageSize
);

public sealed record MeetingSearchResultDto(
    Guid Id,
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    MeetingStatusEnum Status,
    Guid OrganizationId,
    int AttendeeCount,
    DateTime CreatedAt
);
