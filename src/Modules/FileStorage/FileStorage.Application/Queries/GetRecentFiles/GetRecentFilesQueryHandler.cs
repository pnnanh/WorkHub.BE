using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using FileStorage.Application.DTOs;
using FileStorage.Domain.Repositories;
using SharedKernel.Interfaces;

namespace FileStorage.Application.Queries.GetRecentFiles;

internal sealed class GetRecentFilesQueryHandler 
    : IQueryHandler<GetRecentFilesQuery, Result<RecentFilesResult>>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetRecentFilesQueryHandler(
        IFileMetadataRepository fileMetadataRepository,
        ICurrentUserService currentUserService)
    {
        _fileMetadataRepository = fileMetadataRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<RecentFilesResult>> Handle(
        GetRecentFilesQuery request, 
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var (files, totalCount) = await _fileMetadataRepository.GetRecentByUserAsync(
            currentUserId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var fileDtos = files.Select(f => new FileMetadataDto(
            f.Id.Value,
            f.FileName,
            f.OriginalFileName,
            f.ContentType,
            f.Size,
            f.UploadedBy,
            f.UploadedAt,
            f.RelatedEntityType,
            f.RelatedEntityId,
            f.AccessControl
        )).ToList();

        return Result<RecentFilesResult>.Success(new RecentFilesResult(
            fileDtos,
            totalCount,
            request.PageNumber,
            request.PageSize
        ));
    }
}
