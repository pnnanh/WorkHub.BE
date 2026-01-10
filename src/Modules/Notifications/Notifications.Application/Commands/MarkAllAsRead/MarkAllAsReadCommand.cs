using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Notifications.Application.Commands.MarkAllAsRead;

public sealed record MarkAllAsReadCommand : ICommand<Result>;
