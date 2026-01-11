using System;

namespace Tasks.API.Requests;

public sealed record AssignTaskRequest(Guid AssigneeId);
