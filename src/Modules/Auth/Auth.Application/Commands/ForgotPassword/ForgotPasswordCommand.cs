using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Auth.Application.Commands.ForgotPassword;

public record ForgotPasswordCommand(
    string Email
) : ICommand<Result>;
