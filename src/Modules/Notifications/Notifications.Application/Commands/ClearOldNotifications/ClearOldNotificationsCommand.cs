using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Notifications.Application.Commands.ClearOldNotifications;

public sealed record ClearOldNotificationsCommand() : ICommand<Result<int>>;
