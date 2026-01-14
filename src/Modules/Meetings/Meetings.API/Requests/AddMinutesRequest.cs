using System.Collections.Generic;

namespace Meetings.API.Requests;

public sealed record AddMinutesRequest(
    string Content,
    List<AddMinutesActionItemDto>? ActionItems);
