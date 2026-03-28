using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Commands.DeactivateUser;

public record DeactivateUserCommand(
    Guid UserId,
    string Reason
) : ICommand<Result>;
