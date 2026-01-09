using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Users.Application.Commands.DeactivateUser;

public record DeactivateUserCommand(
    Guid UserId,
    string Reason
) : ICommand<Result>;
