using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Meetings.Application.Queries.ListMeetings;

public sealed record MeetingListItemDto(
    Guid Id,
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    MeetingStatus Status,
    Guid OrganizerId,
    int AttendeeCount,
    string? Location);

public sealed record ListMeetingsQuery(
    DateTime? StartDate,
    DateTime? EndDate,
    MeetingStatus? Status,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<Result<PagedList<MeetingListItemDto>>>;
