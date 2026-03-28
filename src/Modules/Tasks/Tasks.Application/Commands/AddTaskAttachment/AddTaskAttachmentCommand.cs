using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.AddTaskAttachment;

public sealed record AddTaskAttachmentCommand(
    Guid TaskId,
    Guid FileId) : ICommand<Result>;
