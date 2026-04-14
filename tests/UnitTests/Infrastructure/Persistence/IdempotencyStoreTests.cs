using BuildingBlocks.Idempotency;
using FluentAssertions;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace UnitTests.Infrastructure.Persistence;

public class IdempotencyStoreTests
{
    [Fact(DisplayName = "PHASE5: IdempotencyStore marks and detects processed message")]
    public async Task MarkAsProcessedAsync_ShouldPersistProcessedMessage()
    {
        await using var dbContext = CreateDbContext();
        var store = new IdempotencyStore(dbContext);
        var messageId = Guid.NewGuid();

        await store.MarkAsProcessedAsync(messageId, "TestHandler", "meta", TestContext.Current.CancellationToken);

        var exists = await store.HasProcessedAsync(messageId, "TestHandler", TestContext.Current.CancellationToken);
        exists.Should().BeTrue();
    }

    [Fact(DisplayName = "PHASE5: IdempotencyStore marks failure and query returns processed")]
    public async Task MarkAsFailedAsync_ShouldPersistFailureRecord()
    {
        await using var dbContext = CreateDbContext();
        var store = new IdempotencyStore(dbContext);
        var messageId = Guid.NewGuid();

        await store.MarkAsFailedAsync(messageId, "FailedHandler", "boom", TestContext.Current.CancellationToken);

        var exists = await store.HasProcessedAsync(messageId, "FailedHandler", TestContext.Current.CancellationToken);
        exists.Should().BeTrue();

        var saved = await dbContext.Set<ProcessedMessage>()
            .SingleAsync(x => x.MessageId == messageId, TestContext.Current.CancellationToken);

        saved.Error.Should().Be("boom");
    }

    [Fact(DisplayName = "PHASE5: IdempotencyStore handler-type filter is respected")]
    public async Task HasProcessedAsync_ShouldRespectHandlerTypeFilter()
    {
        await using var dbContext = CreateDbContext();
        var store = new IdempotencyStore(dbContext);
        var messageId = Guid.NewGuid();

        await store.MarkAsProcessedAsync(messageId, "HandlerA", null, TestContext.Current.CancellationToken);

        var forHandlerA = await store.HasProcessedAsync(messageId, "HandlerA", TestContext.Current.CancellationToken);
        var forHandlerB = await store.HasProcessedAsync(messageId, "HandlerB", TestContext.Current.CancellationToken);

        forHandlerA.Should().BeTrue();
        forHandlerB.Should().BeFalse();
    }

    private static DbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<TestIdempotencyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new TestIdempotencyDbContext(options);
    }

    private sealed class TestIdempotencyDbContext : DbContext
    {
        public TestIdempotencyDbContext(DbContextOptions<TestIdempotencyDbContext> options)
            : base(options)
        {
        }

        public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();
    }
}
