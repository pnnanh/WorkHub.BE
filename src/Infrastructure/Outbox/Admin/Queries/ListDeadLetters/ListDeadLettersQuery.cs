using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;

namespace Infrastructure.Outbox.Admin.Queries.ListDeadLetters;

public sealed record ListDeadLettersQuery(
    int PageNumber = 1,
    int PageSize = 20)
    : IQuery<Result<PagedList<DeadLetterDto>>>, IBypassOrganizationScope;
