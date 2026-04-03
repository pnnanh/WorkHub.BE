using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;
using FileStorage.Application.ReadStores;
using SharedKernel.Interfaces;

namespace FileStorage.Application.Queries.GetRecentFiles;

internal sealed class GetRecentFilesQueryHandler 
    : IQueryHandler<GetRecentFilesQuery, Result<RecentFilesResult>>
{
    private readonly IFileStorageReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;

    public GetRecentFilesQueryHandler(
        IFileStorageReadStore readStore,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<RecentFilesResult>> Handle(
        GetRecentFilesQuery request, 
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<RecentFilesResult>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var (fileDtos, totalCount) = await _readStore.GetRecentByUserAsync(
            currentUserId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return Result<RecentFilesResult>.Success(new RecentFilesResult(
            fileDtos,
            totalCount,
            request.PageNumber,
            request.PageSize
        ));
    }
}
