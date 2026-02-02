using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Microsoft.Extensions.Logging;
using Users.Domain.Repositories;

namespace Auth.Application.Commands.ResetPassword;

internal sealed class ResetPasswordCommandHandler : ICommandHandler<ResetPasswordCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<ResetPasswordCommandHandler> _logger;

    public ResetPasswordCommandHandler(
        IUserRepository userRepository,
        ILogger<ResetPasswordCommandHandler> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        // Find user by reset token
        var user = await _userRepository.GetByResetTokenAsync(request.ResetToken, cancellationToken);
        
        if (user is null)
        {
            _logger.LogWarning("Password reset attempted with invalid or expired token");
            return Result.Failure(Error.NotFound("Auth.InvalidToken", "Invalid or expired reset token"));
        }

        // Verify and reset password
        var resetResult = user.ResetPassword(request.ResetToken, request.NewPassword);
        if (resetResult.IsFailure)
        {
            _logger.LogWarning("Password reset failed for user {UserId}: {Error}", user.Id, resetResult.Error.Message);
            return resetResult;
        }

        await _userRepository.UpdateAsync(user, cancellationToken);

        _logger.LogInformation("Password successfully reset for user {UserId}", user.Id);

        return Result.Success();
    }
}
