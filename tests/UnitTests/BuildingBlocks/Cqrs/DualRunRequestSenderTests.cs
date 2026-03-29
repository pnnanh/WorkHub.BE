using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace UnitTests.BuildingBlocks.Cqrs;

public class DualRunRequestSenderTests
{
    [Fact(DisplayName = "CQRS-MIG-P2 Dual-run query should record parity match when results are equal")]
    public async Task Send_Query_ShouldRecordParityMatch_WhenResultsAreEqual()
    {
        var telemetry = Substitute.For<IMediatorMigrationTelemetry>();
        var logger = Substitute.For<ILogger<DualRunRequestSender>>();

        var query = new TestQuery("same");

        var primaryServices = new ServiceCollection();
        primaryServices.AddSingleton<IQueryHandler<TestQuery, Result<string>>>(
            new TestQueryHandler(() => Result<string>.Success("same")));
        var primarySender = new DefaultRequestSenderAdapter(
            new CustomRequestSender(primaryServices.BuildServiceProvider()));

        var shadowServices = new ServiceCollection();
        shadowServices.AddSingleton<IQueryHandler<TestQuery, Result<string>>>(
            new TestQueryHandler(() => Result<string>.Success("same")));

        var shadowSender = new CustomRequestSender(shadowServices.BuildServiceProvider());
        var sender = new DualRunRequestSender(
            primarySender,
            shadowSender,
            Options.Create(new MediatorMigrationOptions { Mode = "DualRun" }),
            telemetry,
            logger);

        var result = await sender.Send(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        telemetry.Received(1).RecordParityMatch(typeof(TestQuery));
        telemetry.DidNotReceive().RecordParityMismatch(Arg.Any<Type>());
    }

    [Fact(DisplayName = "CQRS-MIG-P2 Dual-run query should record parity mismatch when results differ")]
    public async Task Send_Query_ShouldRecordParityMismatch_WhenResultsDiffer()
    {
        var telemetry = Substitute.For<IMediatorMigrationTelemetry>();
        var logger = Substitute.For<ILogger<DualRunRequestSender>>();

        var query = new TestQuery("primary");

        var primaryServices = new ServiceCollection();
        primaryServices.AddSingleton<IQueryHandler<TestQuery, Result<string>>>(
            new TestQueryHandler(() => Result<string>.Success("primary")));
        var primarySender = new DefaultRequestSenderAdapter(
            new CustomRequestSender(primaryServices.BuildServiceProvider()));

        var shadowServices = new ServiceCollection();
        shadowServices.AddSingleton<IQueryHandler<TestQuery, Result<string>>>(
            new TestQueryHandler(() => Result<string>.Success("shadow")));

        var shadowSender = new CustomRequestSender(shadowServices.BuildServiceProvider());
        var sender = new DualRunRequestSender(
            primarySender,
            shadowSender,
            Options.Create(new MediatorMigrationOptions { Mode = "DualRun" }),
            telemetry,
            logger);

        await sender.Send(query, CancellationToken.None);

        telemetry.Received(1).RecordParityMismatch(typeof(TestQuery));
    }

    [Fact(DisplayName = "CQRS-MIG-P2 Dual-run query should record shadow execution error on shadow failure")]
    public async Task Send_Query_ShouldRecordShadowExecutionError_WhenShadowFails()
    {
        var telemetry = Substitute.For<IMediatorMigrationTelemetry>();
        var logger = Substitute.For<ILogger<DualRunRequestSender>>();

        var query = new TestQuery("ok");

        var primaryServices = new ServiceCollection();
        primaryServices.AddSingleton<IQueryHandler<TestQuery, Result<string>>>(
            new TestQueryHandler(() => Result<string>.Success("ok")));
        var primarySender = new DefaultRequestSenderAdapter(
            new CustomRequestSender(primaryServices.BuildServiceProvider()));

        // No handler registration => CustomRequestSender shadow execution fails.
        var shadowSender = new CustomRequestSender(new ServiceCollection().BuildServiceProvider());
        var sender = new DualRunRequestSender(
            primarySender,
            shadowSender,
            Options.Create(new MediatorMigrationOptions { Mode = "DualRun" }),
            telemetry,
            logger);

        var result = await sender.Send(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        telemetry.Received(1).RecordShadowExecutionError(typeof(TestQuery), Arg.Any<Exception>());
    }

    private sealed record TestQuery(string Value) : IQuery<Result<string>>;

    private sealed class TestQueryHandler : IQueryHandler<TestQuery, Result<string>>
    {
        private readonly Func<Result<string>> _resultFactory;

        public TestQueryHandler(Func<Result<string>> resultFactory)
        {
            _resultFactory = resultFactory;
        }

        public Task<Result<string>> Handle(TestQuery request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_resultFactory());
        }
    }
}
