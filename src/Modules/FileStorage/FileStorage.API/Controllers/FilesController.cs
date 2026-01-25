using FileStorage.API.Requests;
using FileStorage.Application.Commands;
using FileStorage.Application.Commands.ShareFile;
using FileStorage.Application.Commands.UpdateFileMetadata;
using FileStorage.Application.DTOs;
using FileStorage.Application.Queries;
using FileStorage.Application.Queries.GetFileStatistics;
using FileStorage.Application.Queries.GetFileUrl;
using FileStorage.Application.Queries.GetRecentFiles;
using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Domain.Enums;

namespace FileStorage.API.Controllers;

[ApiController]
[Route("api/v1/files")]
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
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadFile([FromForm] UploadFileRequest request, CancellationToken cancellationToken = default)
    {
        var command = new UploadFileCommand(
            request.File,
            request.RelatedEntityType,
            request.RelatedEntityId,
            request.AccessControl);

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

    [HttpGet("statistics")]
        public async Task<IActionResult> GetStatistics(
            [FromQuery] Guid organizationId,
            CancellationToken cancellationToken)
        {
            var query = new GetFileStatisticsQuery(organizationId);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }

        [HttpGet("{id:guid}/url")]
        public async Task<IActionResult> GetFileUrl(
            Guid id,
            [FromQuery] int expiryMinutes = 60,
            CancellationToken cancellationToken = default)
        {
            var query = new GetFileUrlQuery(id, expiryMinutes);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : NotFound(result.Error);
        }

        [HttpPut("{id:guid}")]
            public async Task<IActionResult> UpdateFileMetadata(
                Guid id,
                [FromBody] UpdateFileMetadataRequest request,
                CancellationToken cancellationToken)
            {
                var command = new UpdateFileMetadataCommand(id, request.NewFileName);
                var result = await _sender.Send(command, cancellationToken);

                return result.IsSuccess
                    ? NoContent()
                    : BadRequest(result.Error);
            }

            [HttpPost("{id:guid}/share")]
            public async Task<IActionResult> ShareFile(
                Guid id,
                [FromBody] ShareFileRequest request,
                CancellationToken cancellationToken)
            {
                var command = new ShareFileCommand(
                    id,
                    request.UserIds,
                    request.GeneratePublicLink,
                    request.ExpiryMinutes);
                var result = await _sender.Send(command, cancellationToken);

                return result.IsSuccess
                    ? Ok(result.Value)
                    : BadRequest(result.Error);
            }

            [HttpGet("recent")]
            public async Task<IActionResult> GetRecentFiles(
                [FromQuery] int pageSize = 20,
                [FromQuery] int pageNumber = 1,
                CancellationToken cancellationToken = default)
            {
                var query = new GetRecentFilesQuery(pageSize, pageNumber);
                var result = await _sender.Send(query, cancellationToken);

                return result.IsSuccess
                    ? Ok(result.Value)
                    : BadRequest(result.Error);
            }
        }
