using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Commands.ClearOldNotifications;

public sealed record ClearOldNotificationsCommand() : ICommand<Result<int>>;
