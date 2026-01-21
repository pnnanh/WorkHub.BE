using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Tasks.Application.Commands.SetReminder;

public sealed record SetReminderCommand(
    Guid TaskId,
    DateTime ReminderAt) : ICommand<Result>;
