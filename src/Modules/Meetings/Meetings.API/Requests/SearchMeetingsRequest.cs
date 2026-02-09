namespace Meetings.API.Requests;

public sealed record SearchMeetingsRequest(
    Guid OrganizationId,
    Guid? TeamId = null,
    SharedKernel.Domain.Enums.MeetingStatus? Status = null,
    DateTime? StartDateFrom = null,
    DateTime? StartDateTo = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20
);
