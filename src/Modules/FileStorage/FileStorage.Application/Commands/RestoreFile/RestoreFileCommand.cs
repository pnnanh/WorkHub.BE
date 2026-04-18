using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace FileStorage.Application.Commands.RestoreFile;

public sealed record RestoreFileCommand(Guid FileId) : ICommand<Result>;
