namespace Tasks.API.Requests;

public sealed record BulkDeleteTasksRequest(List<Guid> TaskIds);
