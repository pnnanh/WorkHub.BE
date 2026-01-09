using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Tasks.Application.Queries.GetTaskDetails;

public sealed record GetTaskDetailsQuery(Guid TaskId) : IQuery<Result<TaskDetailsDto>>;
