using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Domain.Enums;

namespace FileStorage.Application.Commands.UpdateFileMetadata;

public sealed record UpdateFileMetadataCommand(
    Guid FileId,
    string? NewFileName,
    FileAccessControl? AccessControl = null
) : ICommand<Result>;
