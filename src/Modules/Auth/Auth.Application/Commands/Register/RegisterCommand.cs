using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Auth.Application.Commands.Register;

public record RegisterCommand(
    string Email,
    string Password,
    string FirstName,
    string LastName
) : ICommand<Result<Guid>>;
