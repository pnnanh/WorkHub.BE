using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Users.Application.Commands.SuspendUser;

public sealed record SuspendUserCommand(
    Guid UserId,
    string? Reason
) : ICommand<Result>;
