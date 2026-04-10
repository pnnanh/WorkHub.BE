using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.ReadStores;
using SharedKernel.Interfaces;

namespace FileStorage.Application.Queries.GetFileStatistics;

public sealed class GetFileStatisticsQueryHandler : IQueryHandler<GetFileStatisticsQuery, Result<FileStatisticsDto>>
{
    private readonly IFileStorageReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;

    public GetFileStatisticsQueryHandler(
        IFileStorageReadStore readStore,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<FileStatisticsDto>> Handle(GetFileStatisticsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<FileStatisticsDto>.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var statistics = await _readStore.GetStatisticsAsync(currentUserId, cancellationToken);
        return Result<FileStatisticsDto>.Success(statistics);
    }
}
