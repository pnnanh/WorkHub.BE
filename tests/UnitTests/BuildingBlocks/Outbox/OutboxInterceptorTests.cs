using BuildingBlocks.Domain;
using BuildingBlocks.Outbox;
using BuildingBlocks.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace UnitTests.BuildingBlocks.Outbox;

public class OutboxInterceptorTests
{
    [Fact(DisplayName = "PHASE5: OutboxInterceptor persists domain events into OutboxMessages")]
    public async Task SavingChangesAsync_ShouldPersistOutboxMessage_WhenAggregateHasDomainEvent()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        var outboxOptions = new DbContextOptionsBuilder<OutboxDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        var factory = new TestOutboxDbContextFactory(outboxOptions);
        var interceptor = new OutboxInterceptor(factory);

        var moduleOptions = new DbContextOptionsBuilder<TestModuleDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .AddInterceptors(interceptor)
            .Options;

        await using var moduleContext = new TestModuleDbContext(moduleOptions);
        moduleContext.Aggregates.Add(TestAggregate.CreateWithEvent());

        await moduleContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        await using var verifyOutboxContext = new OutboxDbContext(outboxOptions);
        var outboxMessages = await verifyOutboxContext.OutboxMessages.ToListAsync(TestContext.Current.CancellationToken);

        outboxMessages.Should().HaveCount(1);
        outboxMessages[0].EventType.Should().Contain(nameof(TestDomainEvent));
        outboxMessages[0].EventData.Should().Contain("occurredOn", "events are serialized with camelCase");
    }

    private sealed class TestOutboxDbContextFactory : IDbContextFactory<OutboxDbContext>
    {
        private readonly DbContextOptions<OutboxDbContext> _options;

        public TestOutboxDbContextFactory(DbContextOptions<OutboxDbContext> options)
        {
            _options = options;
        }

        public OutboxDbContext CreateDbContext() => new(_options);

        public Task<OutboxDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new OutboxDbContext(_options));
    }

    private sealed class TestModuleDbContext : DbContext
    {
        public TestModuleDbContext(DbContextOptions<TestModuleDbContext> options)
            : base(options)
        {
        }

        public DbSet<TestAggregate> Aggregates => Set<TestAggregate>();
    }

    private sealed class TestAggregate : AggregateRoot<Guid>
    {
        private TestAggregate(Guid id) : base(id)
        {
        }

        private TestAggregate()
        {
        }

        public static TestAggregate CreateWithEvent()
        {
            var aggregate = new TestAggregate(Guid.NewGuid());
            typeof(AggregateRoot<Guid>)
                .GetProperty("RowVersion", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
                .SetValue(aggregate, new byte[] { 1 });

            aggregate.RaiseDomainEvent(new TestDomainEvent());
            return aggregate;
        }
    }

    private sealed record TestDomainEvent : DomainEvent;
}
