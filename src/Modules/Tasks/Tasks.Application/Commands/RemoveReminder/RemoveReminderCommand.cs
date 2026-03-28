using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.RemoveReminder;

public sealed record RemoveReminderCommand(
    Guid TaskId,
    Guid RequestingUserId) : ICommand<Result>;


