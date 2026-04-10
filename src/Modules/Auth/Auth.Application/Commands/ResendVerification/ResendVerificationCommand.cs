using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Auth.Application.Commands.ResendVerification;

public record ResendVerificationCommand(string Email) : ICommand<Result>;
