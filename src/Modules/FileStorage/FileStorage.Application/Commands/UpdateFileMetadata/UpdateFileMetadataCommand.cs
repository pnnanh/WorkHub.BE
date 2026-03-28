using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace FileStorage.Application.Commands.UpdateFileMetadata;

public sealed record UpdateFileMetadataCommand(
    Guid FileId,
    string? NewFileName,
    FileAccessControl? AccessControl = null
) : ICommand<Result>;
