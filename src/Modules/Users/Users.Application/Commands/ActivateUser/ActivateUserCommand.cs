using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Commands.ActivateUser;

public record ActivateUserCommand(
    Guid UserId
) : ICommand<Result>;
