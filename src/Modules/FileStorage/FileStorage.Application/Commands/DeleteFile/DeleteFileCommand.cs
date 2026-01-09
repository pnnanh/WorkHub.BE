using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace FileStorage.Application.Commands.DeleteFile;

public sealed record DeleteFileCommand(Guid FileId) : ICommand<Result>;
