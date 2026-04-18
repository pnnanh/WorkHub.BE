using BuildingBlocks.Cqrs;
using BuildingBlocks.Outbox;
using BuildingBlocks.Results;
using Infrastructure.Outbox.Admin.Operations;
using Infrastructure.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Outbox.Admin.Commands.StartDeadLetterRetryOperation;

internal sealed class StartDeadLetterRetryOperationCommandHandler
    : ICommandHandler<StartDeadLetterRetryOperationCommand, Result<Guid>>
{
    private const int MinBatchSize = 1;
    private const int MaxBatchSize = 1000;
    private const int MinConcurrency = 1;
    private const int MaxConcurrency = 16;

    private readonly OutboxDbContext _outboxDbContext;
    private readonly IDistributedRateLimiter _rateLimiter;
    private readonly IDeadLetterRetryOperationTracker _tracker;
    private readonly DeadLetterRetryOperationProcessor _processor;
    private readonly ILogger<StartDeadLetterRetryOperationCommandHandler> _logger;

    public StartDeadLetterRetryOperationCommandHandler(
        OutboxDbContext outboxDbContext,
        IDistributedRateLimiter rateLimiter,
        IDeadLetterRetryOperationTracker tracker,
        DeadLetterRetryOperationProcessor processor,
        ILogger<StartDeadLetterRetryOperationCommandHandler> logger)
    {
        _outboxDbContext = outboxDbContext;
        _rateLimiter = rateLimiter;
        _tracker = tracker;
        _processor = processor;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(
        StartDeadLetterRetryOperationCommand request,
        CancellationToken cancellationToken)
    {
        if (request.BatchSize is < MinBatchSize or > MaxBatchSize)
        {
            return Result<Guid>.Failure(
                Error.Validation(
                    ErrorCodes.GeneralBadRequest,
                    $"Batch size must be between {MinBatchSize} and {MaxBatchSize}."));
        }

        if (request.MaxConcurrency is < MinConcurrency or > MaxConcurrency)
        {
            return Result<Guid>.Failure(
                Error.Validation(
                    ErrorCodes.GeneralBadRequest,
                    $"Max concurrency must be between {MinConcurrency} and {MaxConcurrency}."));
        }

        var throttleKey = request.TenantId?.ToString() ?? "global";
        var rateLimit = await _rateLimiter.CheckRateLimitAsync(
            throttleKey,
            "dead-letter-retry",
            maxRequests: 3,
            window: TimeSpan.FromMinutes(1),
            cancellationToken);

        if (!rateLimit.IsAllowed)
        {
            return Result<Guid>.Failure(
                Error.Conflict(
                    ErrorCodes.GeneralConflict,
                    "Retry operation rate limit exceeded for this tenant scope."));
        }

        var query = _outboxDbContext.OutboxDeadLetters.AsNoTracking();
        if (request.TenantId.HasValue)
        {
            query = query.Where(x => x.AggregateId == request.TenantId.Value);
        }

        var totalItems = await query
            .Take(request.BatchSize)
            .CountAsync(cancellationToken);

        if (totalItems == 0)
        {
            return Result<Guid>.Failure(
                Error.NotFound(ErrorCodes.GeneralNotFound, "No dead-letter messages found for retry."));
        }

        var operationId = Guid.NewGuid();
        _tracker.Create(operationId, request.TenantId, totalItems);

        _ = Task.Run(
            () => _processor.StartAsync(
                operationId,
                request.TenantId,
                request.MaxConcurrency,
                request.BatchSize,
                CancellationToken.None),
            CancellationToken.None);

        _logger.LogInformation(
            "Started dead-letter retry operation {OperationId} for tenant scope {TenantScope} with batch size {BatchSize} and concurrency {Concurrency}",
            operationId,
            throttleKey,
            request.BatchSize,
            request.MaxConcurrency);

        return Result<Guid>.Success(operationId);
    }
}
