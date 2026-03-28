using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace FileStorage.Application.Commands.DeleteFile;

public sealed record DeleteFileCommand(Guid FileId) : ICommand<Result>;
