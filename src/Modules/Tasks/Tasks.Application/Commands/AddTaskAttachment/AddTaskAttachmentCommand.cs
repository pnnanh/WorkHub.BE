using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Tasks.Application.Commands.AddTaskAttachment;

public sealed record AddTaskAttachmentCommand(
    Guid TaskId,
    Guid FileId) : ICommand<Result>;
