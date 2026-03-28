using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.SetReminder;

public sealed record SetReminderCommand(
    Guid TaskId,
    DateTime ReminderAt,
    Guid RequestingUserId) : ICommand<Result>;


