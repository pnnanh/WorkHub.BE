using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using FileStorage.Application.DTOs;
using FileStorage.Application.Queries;
using FileStorage.Domain.Repositories;
using SharedKernel.Interfaces;

namespace FileStorage.Application.Handlers;

internal sealed class ListFilesQueryHandler
    : IQueryHandler<ListFilesQuery, Result<List<FileMetadataDto>>>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly ICurrentUserService _currentUserService;

    public ListFilesQueryHandler(
        IFileMetadataRepository fileMetadataRepository,
        ICurrentUserService currentUserService)
    {
        _fileMetadataRepository = fileMetadataRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<FileMetadataDto>>> Handle(
        ListFilesQuery request,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var files = await _fileMetadataRepository.GetByUserIdAsync(
            currentUserId,
            request.PageSize,
            request.PageNumber,
            cancellationToken);

        var dtos = files.Select(f => new FileMetadataDto(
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

        return Result<List<FileMetadataDto>>.Success(dtos);
    }
}
