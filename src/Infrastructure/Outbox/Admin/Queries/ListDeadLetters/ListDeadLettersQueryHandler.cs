using BuildingBlocks.Cqrs;
using BuildingBlocks.Outbox;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Outbox.Admin.Queries.ListDeadLetters;

internal sealed class ListDeadLettersQueryHandler
    : IQueryHandler<ListDeadLettersQuery, Result<PagedList<DeadLetterDto>>>
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    private readonly OutboxDbContext _outboxDbContext;

    public ListDeadLettersQueryHandler(OutboxDbContext outboxDbContext)
    {
        _outboxDbContext = outboxDbContext;
    }

    public async Task<Result<PagedList<DeadLetterDto>>> Handle(
        ListDeadLettersQuery request,
        CancellationToken cancellationToken)
    {
        var pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
        var pageSize = request.PageSize switch
        {
            < 1 => DefaultPageSize,
            > MaxPageSize => MaxPageSize,
            _ => request.PageSize
        };

        var query = _outboxDbContext.OutboxDeadLetters
            .AsNoTracking()
            .OrderByDescending(x => x.FailedOnUtc)
            .ThenByDescending(x => x.Id);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => DeadLetterDto.FromEntity(x))
            .ToListAsync(cancellationToken);

        return Result<PagedList<DeadLetterDto>>.Success(
            PagedList<DeadLetterDto>.Create(items, pageNumber, pageSize, totalCount));
    }
}
