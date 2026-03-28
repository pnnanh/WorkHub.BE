using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Commands.SuspendUser;

public sealed record SuspendUserCommand(
    Guid UserId,
    string? Reason
) : ICommand<Result>;
