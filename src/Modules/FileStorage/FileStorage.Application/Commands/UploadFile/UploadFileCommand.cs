using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;
using SharedKernel.Domain.Enums;

namespace FileStorage.Application.Commands.UploadFile;

public sealed record UploadFileCommand(
    FileUploadData File,
    string? RelatedEntityType,
    Guid? RelatedEntityId,
    FileAccessControl AccessControl) : ICommand<Result<Guid>>;
