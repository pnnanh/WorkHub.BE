using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Queries.GetTaskHistory;

public sealed record GetTaskHistoryQuery(Guid TaskId) : IQuery<Result<List<TaskHistoryDto>>>;

public sealed record TaskHistoryDto(
    Guid Id,
    Guid TaskId,
    Guid UserId,
    string? UserName,
    string Action,
    string? OldValue,
    string? NewValue,
    DateTime ChangedAt
);
