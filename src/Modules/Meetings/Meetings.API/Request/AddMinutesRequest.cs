using System.Collections.Generic;

namespace Meetings.API.Request;

public sealed record AddMinutesRequest(
    string Content,
    List<AddMinutesActionItemDto>? ActionItems);
