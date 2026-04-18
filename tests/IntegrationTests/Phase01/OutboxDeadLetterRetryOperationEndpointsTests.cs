using BuildingBlocks.Results;
using FluentAssertions;
using Infrastructure.Outbox.Admin.Commands.StartDeadLetterRetryOperation;
using Infrastructure.Outbox.Admin.Queries.GetDeadLetterRetryOperation;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace IntegrationTests.Phase01;

public sealed class OutboxDeadLetterRetryOperationEndpointsTests
{
    [Fact(DisplayName = "PHASE1-INT-04 Start dead-letter retry operation should dispatch command and return operation id")]
    public async Task StartRetryOperation_ShouldReturnOperationId()
    {
        var ct = TestContext.Current.CancellationToken;
        var expectedOperationId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var invoked = false;

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            StartDeadLetterRetryOperationCommand command
                when command.TenantId == tenantId
                     && command.BatchSize == 120
                     && command.MaxConcurrency == 5
                => MarkInvoked(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/v1/admin/outbox/dead-letters/retry-operations",
            new { tenantId, batchSize = 120, maxConcurrency = 5 },
            ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        invoked.Should().BeTrue();

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        payload.TryGetProperty("operationId", out var operationIdProp).Should().BeTrue();
        Guid.Parse(operationIdProp.GetString()!).Should().Be(expectedOperationId);

        Result<Guid> MarkInvoked()
        {
            invoked = true;
            return Result<Guid>.Success(expectedOperationId);
        }
    }

    [Fact(DisplayName = "PHASE1-INT-05 Get dead-letter retry operation should dispatch query and return progress")]
    public async Task GetRetryOperation_ShouldReturnProgress()
    {
        var ct = TestContext.Current.CancellationToken;
        var operationId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var invoked = false;

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            GetDeadLetterRetryOperationQuery query when query.OperationId == operationId => MarkInvoked(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.GetAsync($"/api/v1/admin/outbox/dead-letters/retry-operations/{operationId}", ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        invoked.Should().BeTrue();

        var payload = await response.Content.ReadFromJsonAsync<DeadLetterRetryOperationDto>(ct);
        payload.Should().NotBeNull();
        payload!.OperationId.Should().Be(operationId);
        payload.TenantId.Should().Be(tenantId);
        payload.TotalItems.Should().Be(20);
        payload.ProcessedItems.Should().Be(12);
        payload.SucceededItems.Should().Be(10);
        payload.FailedItems.Should().Be(2);
        payload.Status.Should().Be("Running");

        Result<DeadLetterRetryOperationDto> MarkInvoked()
        {
            invoked = true;
            return Result<DeadLetterRetryOperationDto>.Success(
                new DeadLetterRetryOperationDto(
                    operationId,
                    tenantId,
                    20,
                    12,
                    10,
                    2,
                    "Running",
                    DateTime.UtcNow.AddMinutes(-1),
                    DateTime.UtcNow.AddSeconds(-40),
                    null,
                    null));
        }
    }

    [Fact(DisplayName = "PHASE1-INT-06 Dead-letter retry operation endpoints should require authentication")]
    public async Task RetryOperationEndpoints_ShouldRequireAuthentication()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var factory = new TestWebApplicationFactory(
            _ => Result.Success(),
            authenticate: false,
            bypassAuthorization: false);

        using var client = factory.CreateClient();

        var startResponse = await client.PostAsJsonAsync(
            "/api/v1/admin/outbox/dead-letters/retry-operations",
            new { tenantId = (Guid?)null, batchSize = 20, maxConcurrency = 2 },
            ct);

        startResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var statusResponse = await client.GetAsync($"/api/v1/admin/outbox/dead-letters/retry-operations/{Guid.NewGuid()}", ct);
        statusResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
