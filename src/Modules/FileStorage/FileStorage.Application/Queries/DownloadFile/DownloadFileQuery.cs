using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;

namespace FileStorage.Application.Queries.DownloadFile;

public sealed record DownloadFileQuery(Guid FileId) : IQuery<Result<FileDownloadDto>>;
