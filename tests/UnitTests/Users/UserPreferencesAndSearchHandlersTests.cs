using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using FluentAssertions;
using NSubstitute;
using SharedKernel.Interfaces;
using Users.Application.Commands.UpdateUserPreferences;
using Users.Application.Queries.GetUserPreferences;
using Users.Application.Queries.ListUsers;
using Users.Application.Queries.SearchUsers;
using Users.Application.ReadStores;

namespace UnitTests.Users;

public class UserPreferencesAndSearchHandlersTests
{
    [Fact(DisplayName = "USERS-P1-01 Get preferences should fail when user is not authenticated")]
    public async Task GetPreferences_ShouldFail_WhenUnauthenticated()
    {
        var store = Substitute.For<IUserPreferencesStore>();
        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.UserId.Returns((Guid?)null);

        var handler = new GetUserPreferencesQueryHandler(store, currentUser);

        var result = await handler.Handle(new GetUserPreferencesQuery(Guid.NewGuid()), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.UserNotAuthenticated);
    }

    [Fact(DisplayName = "USERS-P1-02 Get preferences should fail when requesting another user")]
    public async Task GetPreferences_ShouldFail_WhenUserMismatch()
    {
        var store = Substitute.For<IUserPreferencesStore>();
        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.UserId.Returns(Guid.NewGuid());

        var handler = new GetUserPreferencesQueryHandler(store, currentUser);

        var result = await handler.Handle(new GetUserPreferencesQuery(Guid.NewGuid()), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.UserNotFound);
        await store.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "USERS-P1-03 Update preferences should persist when current user matches")]
    public async Task UpdatePreferences_ShouldPersist_WhenUserMatches()
    {
        var userId = Guid.NewGuid();

        var store = Substitute.For<IUserPreferencesStore>();
        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.UserId.Returns(userId);

        var handler = new UpdateUserPreferencesCommandHandler(store, currentUser);

        var result = await handler.Handle(
            new UpdateUserPreferencesCommand(
                userId,
                Theme: "dark",
                Language: "vi",
                TimeZone: "Asia/Ho_Chi_Minh",
                EmailDigest: false,
                DateFormat: "dd/MM/yyyy"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await store.Received(1).SetAsync(
            Arg.Is<UserPreferencesDto>(x =>
                x.UserId == userId
                && x.Theme == "dark"
                && x.Language == "vi"
                && x.TimeZone == "Asia/Ho_Chi_Minh"
                && !x.EmailDigest
                && x.DateFormat == "dd/MM/yyyy"),
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "USERS-P1-04 Search users should map paged read-store response")]
    public async Task SearchUsers_ShouldReturnMappedResponse()
    {
        var readStore = Substitute.For<IUsersReadStore>();
        var organizationId = Guid.NewGuid();

        var paged = new PagedList<UserListItemDto>(
            new List<UserListItemDto>
            {
                new(Guid.NewGuid(), "a@workhub.local", "A", "User", "Active", DateTime.UtcNow),
                new(Guid.NewGuid(), "b@workhub.local", "B", "User", "Active", DateTime.UtcNow)
            },
            totalCount: 2,
            pageNumber: 1,
            pageSize: 20);

        readStore.GetUsersAsync(1, 20, "a", null, Arg.Any<CancellationToken>())
            .Returns(paged);

        var handler = new SearchUsersQueryHandler(readStore);

        var result = await handler.Handle(new SearchUsersQuery("a", organizationId, 1, 20), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalCount.Should().Be(2);
        result.Value.Users.Should().HaveCount(2);
        result.Value.Users.All(u => u.CurrentOrganizationId == organizationId).Should().BeTrue();
    }
}
