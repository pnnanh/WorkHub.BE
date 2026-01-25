using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace FileStorage.Application.Commands.UpdateFileMetadata;

public sealed record UpdateFileMetadataCommand(
    Guid FileId,
    string? NewFileName
) : ICommand<Result>;
