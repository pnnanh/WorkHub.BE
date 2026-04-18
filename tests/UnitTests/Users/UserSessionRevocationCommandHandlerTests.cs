using BuildingBlocks.Results;
using FluentAssertions;
using NSubstitute;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using Users.Application;
using Users.Application.Commands.DeactivateUser;
using Users.Application.Commands.SuspendUser;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace UnitTests.Users;

public class UserSessionRevocationCommandHandlerTests
{
    [Fact(DisplayName = "USERS-P1-01 Deactivate user should revoke all sessions on success")]
    public async Task DeactivateUser_ShouldRevokeSessions_WhenDeactivationSucceeds()
    {
        var userId = Guid.NewGuid();
        var userRepository = Substitute.For<IUserRepository>();
        var currentUser = Substitute.For<ICurrentUserService>();
        var unitOfWork = Substitute.For<IUsersUnitOfWork>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        var tokenRevocationService = Substitute.For<ITokenRevocationService>();

        var user = CreateActiveUser();
        dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);
        currentUser.UserId.Returns(userId);
        userRepository.GetByIdAsync(Arg.Is<UserId>(id => id.Value == userId), Arg.Any<CancellationToken>())
            .Returns(user);

        var handler = new DeactivateUserCommandHandler(
            userRepository,
            currentUser,
            unitOfWork,
            dateTimeProvider,
            tokenRevocationService,
            Substitute.For<ISessionTerminator>());

        var result = await handler.Handle(new DeactivateUserCommand(userId, "Security hardening"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await tokenRevocationService.Received(1).RevokeAllUserSessionsAsync(userId, Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "USERS-P1-02 Deactivate user should not revoke sessions when user not found")]
    public async Task DeactivateUser_ShouldNotRevokeSessions_WhenUserMissing()
    {
        var userId = Guid.NewGuid();
        var userRepository = Substitute.For<IUserRepository>();
        var currentUser = Substitute.For<ICurrentUserService>();
        var unitOfWork = Substitute.For<IUsersUnitOfWork>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        var tokenRevocationService = Substitute.For<ITokenRevocationService>();

        dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);
        currentUser.UserId.Returns(userId);
        userRepository.GetByIdAsync(Arg.Is<UserId>(id => id.Value == userId), Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var handler = new DeactivateUserCommandHandler(
            userRepository,
            currentUser,
            unitOfWork,
            dateTimeProvider,
            tokenRevocationService,
            Substitute.For<ISessionTerminator>());

        var result = await handler.Handle(new DeactivateUserCommand(userId, "Security hardening"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        await tokenRevocationService.DidNotReceive().RevokeAllUserSessionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "USERS-P1-03 Suspend user should revoke all sessions on success")]
    public async Task SuspendUser_ShouldRevokeSessions_WhenSuspensionSucceeds()
    {
        var userId = Guid.NewGuid();
        var userRepository = Substitute.For<IUserRepository>();
        var currentUser = Substitute.For<ICurrentUserService>();
        var unitOfWork = Substitute.For<IUsersUnitOfWork>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        var tokenRevocationService = Substitute.For<ITokenRevocationService>();

        var user = CreateActiveUser();
        dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);
        currentUser.IsInRole(Arg.Any<string>()).Returns(true);
        userRepository.GetByIdAsync(Arg.Is<UserId>(id => id.Value == userId), Arg.Any<CancellationToken>())
            .Returns(user);

        var handler = new SuspendUserCommandHandler(
            userRepository,
            currentUser,
            unitOfWork,
            dateTimeProvider,
            tokenRevocationService);

        var result = await handler.Handle(new SuspendUserCommand(userId, "Policy violation"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await tokenRevocationService.Received(1).RevokeAllUserSessionsAsync(userId, Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "USERS-P1-04 Suspend user should not revoke sessions when caller is not admin")]
    public async Task SuspendUser_ShouldNotRevokeSessions_WhenCallerIsNotAdmin()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var currentUser = Substitute.For<ICurrentUserService>();
        var unitOfWork = Substitute.For<IUsersUnitOfWork>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        var tokenRevocationService = Substitute.For<ITokenRevocationService>();

        currentUser.IsInRole(Arg.Any<string>()).Returns(false);

        var handler = new SuspendUserCommandHandler(
            userRepository,
            currentUser,
            unitOfWork,
            dateTimeProvider,
            tokenRevocationService);

        var result = await handler.Handle(new SuspendUserCommand(Guid.NewGuid(), "Policy violation"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        await tokenRevocationService.DidNotReceive().RevokeAllUserSessionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    private static User CreateActiveUser()
    {
        var email = global::SharedKernel.Domain.ValueObjects.Email.Create($"active-{Guid.NewGuid():N}@workhub.local").Value;
        var user = User.Create(email, "Active", "User", "StrongPass1", DateTime.UtcNow).Value;
        user.VerifyEmail(user.VerificationToken!, DateTime.UtcNow);
        return user;
    }
}
