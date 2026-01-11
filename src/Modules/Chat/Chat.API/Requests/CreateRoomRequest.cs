using System;
using System.Collections.Generic;
using SharedKernel.Domain.Enums;

namespace Chat.API.Requests;

public sealed record CreateRoomRequest(
    string? Name,
    ChatRoomType Type,
    List<Guid> MemberIds);
