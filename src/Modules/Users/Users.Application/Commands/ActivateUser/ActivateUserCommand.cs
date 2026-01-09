using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Users.Application.Commands.ActivateUser;

public record ActivateUserCommand(
    Guid UserId
) : ICommand<Result>;
