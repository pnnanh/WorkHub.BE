using BuildingBlocks.Domain;
using BuildingBlocks.Outbox;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using System.Text.Json;

namespace UnitTests.BuildingBlocks.Outbox;

public class OutboxProcessorTests
{
    [Fact(DisplayName = "PHASE5: OutboxProcessor publishes and marks message as processed")]
    public async Task ProcessAsync_ShouldPublishAndMarkAsProcessed()
    {
        var repository = Substitute.For<IOutboxRepository>();
        var publisher = Substitute.For<IEventPublisher>();
        var logger = Substitute.For<ILogger<OutboxProcessor>>();
        var options = Options.Create(new OutboxOptions { BatchSize = 10, MaxRetryAttempts = 5 });

        var domainEvent = new TestDomainEvent();
        var message = OutboxMessage.Create(
            aggregateType: "TestAggregate",
            aggregateId: Guid.NewGuid(),
            eventType: typeof(TestDomainEvent).AssemblyQualifiedName!,
            eventData: JsonSerializer.Serialize(domainEvent),
            correlationId: null,
            causationId: null);

        repository.GetUnprocessedAsync(10, Arg.Any<CancellationToken>())
            .Returns([message]);

        var sut = new OutboxProcessor(repository, publisher, options, logger);

        await sut.ProcessAsync(TestContext.Current.CancellationToken);

        await publisher.Received(1).Publish(Arg.Any<IDomainEvent>(), Arg.Any<CancellationToken>());
        await repository.Received(1).UpdateAsync(
            Arg.Is<OutboxMessage>(m => m.IsProcessed),
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "PHASE5: OutboxProcessor moves poison message to dead letter")]
    public async Task ProcessAsync_ShouldMovePoisonMessageToDeadLetter()
    {
        var repository = Substitute.For<IOutboxRepository>();
        var publisher = Substitute.For<IEventPublisher>();
        var logger = Substitute.For<ILogger<OutboxProcessor>>();
        var options = Options.Create(new OutboxOptions { BatchSize = 10, MaxRetryAttempts = 3 });

        var message = OutboxMessage.Create(
            aggregateType: "TestAggregate",
            aggregateId: Guid.NewGuid(),
            eventType: typeof(TestDomainEvent).AssemblyQualifiedName!,
            eventData: JsonSerializer.Serialize(new TestDomainEvent()),
            correlationId: null,
            causationId: null);

        message.MarkAsFailed("e1");
        message.MarkAsFailed("e2");
        message.MarkAsFailed("e3");

        repository.GetUnprocessedAsync(10, Arg.Any<CancellationToken>())
            .Returns([message]);

        var sut = new OutboxProcessor(repository, publisher, options, logger);

        await sut.ProcessAsync(TestContext.Current.CancellationToken);

        await repository.Received(1).MoveToDeadLetterAsync(
            message,
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
        await publisher.DidNotReceive().Publish(Arg.Any<IDomainEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "PHASE5: OutboxProcessor cleanup deletes old processed messages")]
    public async Task CleanupAsync_ShouldDeleteProcessedMessages()
    {
        var repository = Substitute.For<IOutboxRepository>();
        var publisher = Substitute.For<IEventPublisher>();
        var logger = Substitute.For<ILogger<OutboxProcessor>>();
        var options = Options.Create(new OutboxOptions { CleanupRetentionDays = 30 });

        repository.DeleteProcessedOlderThanAsync(30, Arg.Any<CancellationToken>())
            .Returns(5);

        var sut = new OutboxProcessor(repository, publisher, options, logger);

        await sut.CleanupAsync(TestContext.Current.CancellationToken);

        await repository.Received(1).DeleteProcessedOlderThanAsync(30, Arg.Any<CancellationToken>());
    }

    private sealed record TestDomainEvent : DomainEvent;
}
