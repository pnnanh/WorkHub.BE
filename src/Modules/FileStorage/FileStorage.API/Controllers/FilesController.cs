using BuildingBlocks.Api;
using BuildingBlocks.Results;
using FileStorage.API.Requests;
using FileStorage.Application.Commands.DeleteFile;
using FileStorage.Application.Commands.ShareFile;
using FileStorage.Application.Commands.UpdateFileMetadata;
using FileStorage.Application.Commands.UploadFile;
using FileStorage.Application.DTOs;
using FileStorage.Application.Queries.DownloadFile;
using FileStorage.Application.Queries.GetFileMetadata;
using FileStorage.Application.Queries.GetFilesByEntity;
using FileStorage.Application.Queries.GetFileStatistics;
using FileStorage.Application.Queries.GetFileUrl;
using FileStorage.Application.Queries.GetRecentFiles;
using FileStorage.Application.Queries.ListFiles;
using BuildingBlocks.Cqrs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FileStorage.API.Responses;

using SharedKernel.Authorization;

namespace FileStorage.API.Controllers;

[ApiController]
[Route("api/v1/files")]
[Authorize]
public sealed class FilesController : ControllerBase
{
    private readonly IRequestSender _sender;

    public FilesController(IRequestSender sender)
    {
        _sender = sender;
    }

    [HttpPost("upload")]
    [Authorize(Policy = Permissions.FileUpload)]
    [RequestSizeLimit(52428800)] // 50MB
    [RequestFormLimits(MultipartBodyLengthLimit = 52428800)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadFile([FromForm] UploadFileRequest request, CancellationToken cancellationToken = default)
    {
        var fileData = new FileUploadData(
            request.File.OpenReadStream(),
            request.File.FileName,
            request.File.ContentType,
            request.File.Length);

        var command = new UploadFileCommand(
            fileData,
            request.RelatedEntityType,
            request.RelatedEntityId,
            request.AccessControl);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => Ok(new FileUploadResponse(value.FileId, value.OriginalFileName, value.FileSize)));
    }

    [HttpGet("{id:guid}/download")]
    [Authorize(Policy = Permissions.FileDownload)]
    public async Task<IActionResult> DownloadFile(Guid id, CancellationToken cancellationToken)
    {
        var query = new DownloadFileQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        if (result.IsFailure)
            return ResultExtensions.ToProblemDetails(result.Error);

        return File(
            result.Value.FileStream,
            result.Value.ContentType,
            result.Value.OriginalFileName);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.FileDownload)]
    public async Task<IActionResult> GetFileMetadata(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetFileMetadataQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet]
    [Authorize(Policy = Permissions.FileDownload)]
    public async Task<IActionResult> ListFiles(
        [FromQuery] int pageSize = 50,
        [FromQuery] int pageNumber = 1,
        CancellationToken cancellationToken = default)
    {
        var query = new ListFilesQuery(pageSize, pageNumber);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.FileDelete)]
    public async Task<IActionResult> DeleteFile(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteFileCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpGet("entity/{type}/{id:guid}")]
    [Authorize(Policy = Permissions.FileDownload)]
    public async Task<IActionResult> GetFilesByEntity(
        string type,
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetFilesByEntityQuery(type, id);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("statistics")]
    [Authorize(Policy = Permissions.FileDownload)]
    public async Task<IActionResult> GetStatistics(
        [FromQuery] Guid organizationId,
        CancellationToken cancellationToken)
    {
        var query = new GetFileStatisticsQuery(organizationId);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("{id:guid}/url")]
    [Authorize(Policy = Permissions.FileDownload)]
    public async Task<IActionResult> GetFileUrl(
        Guid id,
        [FromQuery] int expiryMinutes = 60,
        CancellationToken cancellationToken = default)
    {
        var query = new GetFileUrlQuery(id, expiryMinutes);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.FileManage)]
    public async Task<IActionResult> UpdateFileMetadata(
        Guid id,
        [FromBody] UpdateFileMetadataRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateFileMetadataCommand(id, request.NewFileName, request.AccessControl);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("{id:guid}/share")]
    [Authorize(Policy = Permissions.FileManage)]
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

        return result.ToActionResult(Ok);
    }

                [HttpGet("recent")]
                [Authorize(Policy = Permissions.FileDownload)]
                public async Task<IActionResult> GetRecentFiles(
                    [FromQuery] int pageSize = 20,
                    [FromQuery] int pageNumber = 1,
                    CancellationToken cancellationToken = default)
                {
                    var query = new GetRecentFilesQuery(pageSize, pageNumber);
                    var result = await _sender.Send(query, cancellationToken);

                    return result.ToActionResult(Ok);
                }
            }

