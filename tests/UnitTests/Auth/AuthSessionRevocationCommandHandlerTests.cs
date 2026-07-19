using Auth.Application.Commands.ChangePassword;
using Auth.Application.Commands.ResetPassword;
using Auth.Application.Services;
using BuildingBlocks.Results;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace UnitTests.Auth;

public class AuthSessionRevocationCommandHandlerTests
{
    [Fact(DisplayName = "AUTH-P1-01 Change password should revoke all user sessions on success")]
    public async Task ChangePassword_ShouldRevokeSessions_WhenPasswordChangedSuccessfully()
    {
        var userId = Guid.NewGuid();
        var authUserLookupService = Substitute.For<IAuthUserLookupService>();
        var tokenRevocationService = Substitute.For<ITokenRevocationService>();

        authUserLookupService.ChangePasswordAsync(userId, "OldStrongPass1", "NewStrongPass1", Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var handler = new ChangePasswordCommandHandler(authUserLookupService, tokenRevocationService, Substitute.For<ISessionTerminator>(), NullLogger<ChangePasswordCommandHandler>.Instance);

        var result = await handler.Handle(
            new ChangePasswordCommand(userId, "OldStrongPass1", "NewStrongPass1"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await tokenRevocationService.Received(1).RevokeAllUserSessionsAsync(userId, Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "AUTH-P1-02 Change password should not revoke sessions when change fails")]
    public async Task ChangePassword_ShouldNotRevokeSessions_WhenPasswordChangeFails()
    {
        var userId = Guid.NewGuid();
        var authUserLookupService = Substitute.For<IAuthUserLookupService>();
        var tokenRevocationService = Substitute.For<ITokenRevocationService>();

        authUserLookupService.ChangePasswordAsync(userId, "wrong", "NewStrongPass1", Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Error.Validation("Auth.InvalidPassword", "Old password is invalid")));

        var handler = new ChangePasswordCommandHandler(authUserLookupService, tokenRevocationService, Substitute.For<ISessionTerminator>(), NullLogger<ChangePasswordCommandHandler>.Instance);

        var result = await handler.Handle(
            new ChangePasswordCommand(userId, "wrong", "NewStrongPass1"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        await tokenRevocationService.DidNotReceive().RevokeAllUserSessionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "AUTH-P1-03 Reset password should revoke all user sessions for reset user")]
    public async Task ResetPassword_ShouldRevokeSessions_WhenResetSucceeds()
    {
        var resetUserId = Guid.NewGuid();
        var authUserLookupService = Substitute.For<IAuthUserLookupService>();
        var tokenRevocationService = Substitute.For<ITokenRevocationService>();

        authUserLookupService.ResetPasswordAsync("valid-token", "NewStrongPass1", Arg.Any<CancellationToken>())
            .Returns(Result<Guid>.Success(resetUserId));

        var handler = new ResetPasswordCommandHandler(
            authUserLookupService,
            NullLogger<ResetPasswordCommandHandler>.Instance,
            tokenRevocationService);

        var result = await handler.Handle(
            new ResetPasswordCommand("valid-token", "NewStrongPass1"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await tokenRevocationService.Received(1).RevokeAllUserSessionsAsync(resetUserId, Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "AUTH-P1-04 Reset password should not revoke sessions when reset fails")]
    public async Task ResetPassword_ShouldNotRevokeSessions_WhenResetFails()
    {
        var authUserLookupService = Substitute.For<IAuthUserLookupService>();
        var tokenRevocationService = Substitute.For<ITokenRevocationService>();

        authUserLookupService.ResetPasswordAsync("expired-token", "NewStrongPass1", Arg.Any<CancellationToken>())
            .Returns(Result<Guid>.Failure(Error.Validation("Auth.ResetTokenExpired", "Reset token expired")));

        var handler = new ResetPasswordCommandHandler(
            authUserLookupService,
            NullLogger<ResetPasswordCommandHandler>.Instance,
            tokenRevocationService);

        var result = await handler.Handle(
            new ResetPasswordCommand("expired-token", "NewStrongPass1"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        await tokenRevocationService.DidNotReceive().RevokeAllUserSessionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }
}
