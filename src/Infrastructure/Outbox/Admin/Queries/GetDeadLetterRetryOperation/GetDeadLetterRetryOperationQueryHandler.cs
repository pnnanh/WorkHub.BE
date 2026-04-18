using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Infrastructure.Outbox.Admin.Operations;

namespace Infrastructure.Outbox.Admin.Queries.GetDeadLetterRetryOperation;

internal sealed class GetDeadLetterRetryOperationQueryHandler
    : IQueryHandler<GetDeadLetterRetryOperationQuery, Result<DeadLetterRetryOperationDto>>
{
    private readonly IDeadLetterRetryOperationTracker _tracker;

    public GetDeadLetterRetryOperationQueryHandler(IDeadLetterRetryOperationTracker tracker)
    {
        _tracker = tracker;
    }

    public Task<Result<DeadLetterRetryOperationDto>> Handle(
        GetDeadLetterRetryOperationQuery request,
        CancellationToken cancellationToken)
    {
        var snapshot = _tracker.Get(request.OperationId);
        if (snapshot is null)
        {
            return Task.FromResult(Result<DeadLetterRetryOperationDto>.Failure(
                Error.NotFound(ErrorCodes.GeneralNotFound, "Retry operation not found.")));
        }

        var dto = new DeadLetterRetryOperationDto(
            snapshot.OperationId,
            snapshot.TenantId,
            snapshot.TotalItems,
            snapshot.ProcessedItems,
            snapshot.SucceededItems,
            snapshot.FailedItems,
            snapshot.Status.ToString(),
            snapshot.CreatedAtUtc,
            snapshot.StartedAtUtc,
            snapshot.CompletedAtUtc,
            snapshot.Error);

        return Task.FromResult(Result<DeadLetterRetryOperationDto>.Success(dto));
    }
}
