using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace WorkHub.Users.Application.Commands.RegisterUser;

public record RegisterUserCommand(string Email, string Password, string FirstName, string LastName) : ICommand<Result<Guid>>;
