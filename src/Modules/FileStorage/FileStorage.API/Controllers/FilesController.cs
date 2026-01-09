using FileStorage.Application.Commands.DeleteFile;
using FileStorage.Application.Commands.UploadFile;
using FileStorage.Application.Queries.GetFileMetadata;
using FileStorage.Application.Queries.ListFiles;
using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Domain.Enums;

namespace FileStorage.API.Controllers;

[ApiController]
[Route("api/files")]
[Authorize]
public sealed class FilesController : ControllerBase
{
    private readonly ISender _sender;
    private readonly IFileStorageService _fileStorageService;
    private readonly FileStorage.Domain.Repositories.IFileMetadataRepository _fileMetadataRepository;

    public FilesController(
        ISender sender,
        IFileStorageService fileStorageService,
        FileStorage.Domain.Repositories.IFileMetadataRepository fileMetadataRepository)
    {
        _sender = sender;
        _fileStorageService = fileStorageService;
        _fileMetadataRepository = fileMetadataRepository;
    }

    [HttpPost("upload")]
    [RequestSizeLimit(52428800)] // 50MB
    [RequestFormLimits(MultipartBodyLengthLimit = 52428800)]
    public async Task<IActionResult> UploadFile(
        [FromForm] IFormFile file,
        [FromForm] string? relatedEntityType,
        [FromForm] Guid? relatedEntityId,
        [FromForm] FileAccessControl accessControl = FileAccessControl.Private,
        CancellationToken cancellationToken = default)
    {
        var command = new UploadFileCommand(
            file,
            relatedEntityType,
            relatedEntityId,
            accessControl);

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { fileId = result.Value })
            : BadRequest(result.Error);
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> DownloadFile(Guid id, CancellationToken cancellationToken)
    {
        var fileMetadata = await _fileMetadataRepository.GetByIdAsync(
            FileMetadataId.From(id),
            cancellationToken);

        if (fileMetadata is null)
            return NotFound(new { error = "File.NotFound", message = "File not found" });

        var fileResult = await _fileStorageService.GetFileAsync(
            fileMetadata.StoragePath,
            cancellationToken);

        if (fileResult.IsFailure)
            return NotFound(fileResult.Error);

        return File(
            fileResult.Value,
            fileMetadata.ContentType,
            fileMetadata.OriginalFileName);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetFileMetadata(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetFileMetadataQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(result.Error);
    }

    [HttpGet]
    public async Task<IActionResult> ListFiles(
        [FromQuery] int pageSize = 50,
        [FromQuery] int pageNumber = 1,
        CancellationToken cancellationToken = default)
    {
        var query = new ListFilesQuery(pageSize, pageNumber);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteFile(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteFileCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpGet("entity/{type}/{id:guid}")]
    public async Task<IActionResult> GetFilesByEntity(
        string type,
        Guid id,
        CancellationToken cancellationToken)
    {
        var files = await _fileMetadataRepository.GetByRelatedEntityAsync(type, id, cancellationToken);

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

        return Ok(dtos);
    }
}
