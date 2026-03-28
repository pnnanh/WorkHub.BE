using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Commands.MarkAllAsRead;

public sealed record MarkAllAsReadCommand : ICommand<Result>;
