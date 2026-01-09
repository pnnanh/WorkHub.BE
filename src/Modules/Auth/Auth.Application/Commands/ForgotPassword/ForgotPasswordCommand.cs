using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Auth.Application.Commands.ForgotPassword;

public record ForgotPasswordCommand(
    string Email
) : ICommand<Result>;
