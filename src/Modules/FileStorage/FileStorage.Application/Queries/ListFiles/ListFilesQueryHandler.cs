using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;
using FileStorage.Application.ReadStores;
using SharedKernel.Interfaces;

namespace FileStorage.Application.Queries.ListFiles;

internal sealed class ListFilesQueryHandler
    : IQueryHandler<ListFilesQuery, Result<List<FileMetadataDto>>>
{
    private readonly IFileStorageReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;

    public ListFilesQueryHandler(
        IFileStorageReadStore readStore,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<FileMetadataDto>>> Handle(
        ListFilesQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<FileMetadataDto>>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var dtos = await _readStore.GetByUserAsync(
            currentUserId,
            request.PageSize,
            request.PageNumber,
            cancellationToken);

        return Result<List<FileMetadataDto>>.Success(dtos);
    }
}
