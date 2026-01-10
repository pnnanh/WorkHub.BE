using System;
using System.Collections.Generic;
using SharedKernel.Domain.Enums;

namespace Chat.API.Request;

public sealed record CreateRoomRequest(
    string? Name,
    ChatRoomType Type,
    List<Guid> MemberIds);
