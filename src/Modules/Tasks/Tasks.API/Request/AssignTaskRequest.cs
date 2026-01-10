using System;

namespace Tasks.API.Request;

public sealed record AssignTaskRequest(Guid AssigneeId);
