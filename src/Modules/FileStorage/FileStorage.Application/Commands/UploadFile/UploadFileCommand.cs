using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Microsoft.AspNetCore.Http;
using SharedKernel.Domain.Enums;

namespace FileStorage.Application.Commands.UploadFile;

public sealed record UploadFileCommand(
    IFormFile File,
    string? RelatedEntityType,
    Guid? RelatedEntityId,
    FileAccessControl AccessControl) : ICommand<Result<Guid>>;
