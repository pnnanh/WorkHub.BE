using Infrastructure.Caching;
using Infrastructure.Services;
using NSubstitute;

namespace UnitTests.Infrastructure.Services;

public sealed class MembershipCacheTests
{
    [Fact(DisplayName = "S1-14 Membership cache should use 45 second TTL for organization IDs by user")]
    public async Task GetOrSetOrganizationIdsForUserAsync_ShouldUseExpectedTtl()
    {
        var cacheService = Substitute.For<ICacheService>();
        var membershipCache = new MembershipCache(cacheService);
        var userId = Guid.NewGuid();

        cacheService
            .GetOrSetAsync(
                Arg.Any<string>(),
                Arg.Any<Func<CancellationToken, Task<List<Guid>>>>(),
                Arg.Any<TimeSpan?>(),
                Arg.Any<CancellationToken>())
            .Returns(async callInfo =>
            {
                var factory = callInfo.ArgAt<Func<CancellationToken, Task<List<Guid>>>>(1);
                var value = await factory(CancellationToken.None);
                return (List<Guid>?)value;
            });

        var expectedOrgIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };

        var result = await membershipCache.GetOrSetOrganizationIdsForUserAsync(
            userId,
            _ => Task.FromResult(expectedOrgIds),
            CancellationToken.None);

        Assert.Equal(expectedOrgIds, result);

        await cacheService.Received(1).GetOrSetAsync(
            $"membership:user:{userId}:org-ids",
            Arg.Any<Func<CancellationToken, Task<List<Guid>>>>(),
            TimeSpan.FromSeconds(45),
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "S1-14 Membership cache invalidation should remove all user membership entries by prefix")]
    public async Task InvalidateForUserAsync_ShouldRemoveByExpectedPrefix()
    {
        var cacheService = Substitute.For<ICacheService>();
        var membershipCache = new MembershipCache(cacheService);
        var userId = Guid.NewGuid();

        await membershipCache.InvalidateForUserAsync(userId, CancellationToken.None);

        await cacheService.Received(1)
            .RemoveByPrefixAsync($"membership:user:{userId}", Arg.Any<CancellationToken>());
    }
}
