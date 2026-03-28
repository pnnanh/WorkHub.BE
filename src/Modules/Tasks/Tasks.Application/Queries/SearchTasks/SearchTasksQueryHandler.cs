using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Tasks.Application.ReadStores;

namespace Tasks.Application.Queries.SearchTasks;

public sealed class SearchTasksQueryHandler : IQueryHandler<SearchTasksQuery, Result<SearchTasksResponse>>
{
    private readonly ITasksReadStore _readStore;

    public SearchTasksQueryHandler(ITasksReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<SearchTasksResponse>> Handle(SearchTasksQuery request, CancellationToken cancellationToken)
    {
        var response = await _readStore.SearchTasksAsync(request, cancellationToken);
        return Result<SearchTasksResponse>.Success(response);
    }
}
