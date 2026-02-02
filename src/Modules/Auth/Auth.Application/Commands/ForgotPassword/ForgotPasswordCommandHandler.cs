using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Microsoft.Extensions.Logging;
using Users.Domain.Repositories;

namespace Auth.Application.Commands.ForgotPassword;

internal sealed class ForgotPasswordCommandHandler : ICommandHandler<ForgotPasswordCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<ForgotPasswordCommandHandler> _logger;

    public ForgotPasswordCommandHandler(
        IUserRepository userRepository,
        ILogger<ForgotPasswordCommandHandler> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        
        // Don't reveal if user exists for security
        if (user is null)
        {
            _logger.LogInformation("Password reset requested for non-existent email: {Email}", request.Email);
            return Result.Success();
        }

        var tokenResult = user.GeneratePasswordResetToken();
        if (tokenResult.IsFailure)
        {
            _logger.LogWarning("Failed to generate reset token for user {UserId}", user.Id);
            return Result.Success(); // Still return success for security
        }

        await _userRepository.UpdateAsync(user, cancellationToken);

        // Email sending will be handled by a domain event handler
        // The PasswordResetRequestedDomainEvent should be raised from the User aggregate
        // and consumed by an event handler in Infrastructure or a separate module

        _logger.LogInformation("Password reset token generated for {Email}", request.Email);

        return Result.Success();
    }
}
