using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Repositories;
using FileStorage.Domain.Services;

namespace FileStorage.Application.Queries.GetFileUrl;

internal sealed class GetFileUrlQueryHandler : IQueryHandler<GetFileUrlQuery, Result<FileUrlDto>>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly IFileStorageService _fileStorageService;

    public GetFileUrlQueryHandler(
        IFileMetadataRepository fileMetadataRepository,
        IFileStorageService fileStorageService)
    {
        _fileMetadataRepository = fileMetadataRepository;
        _fileStorageService = fileStorageService;
    }

    public async Task<Result<FileUrlDto>> Handle(GetFileUrlQuery request, CancellationToken cancellationToken)
    {
        var fileMetadata = await _fileMetadataRepository.GetByIdAsync(
            FileMetadataId.From(request.FileId),
            cancellationToken);

        if (fileMetadata is null)
            return Result<FileUrlDto>.Failure(Error.NotFound(ErrorCodes.FileNotFound, "File not found"));

        var expiresAt = DateTime.UtcNow.AddMinutes(request.ExpiryMinutes);
        var urlResult = await _fileStorageService.GetTemporaryUrlAsync(
            fileMetadata.StoragePath,
            expiresAt,
            cancellationToken);

        if (urlResult.IsFailure)
            return Result<FileUrlDto>.Failure(urlResult.Error);

        return Result<FileUrlDto>.Success(new FileUrlDto(
            request.FileId,
            urlResult.Value,
            expiresAt
        ));
    }
}
