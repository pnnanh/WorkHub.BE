using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Queries.GetTaskAttachments;

public sealed record GetTaskAttachmentsQuery(Guid TaskId) : IQuery<Result<List<TaskAttachmentDto>>>;

public sealed record TaskAttachmentDto(
    Guid FileId,
    string FileName,
    string ContentType,
    long Size,
    Guid UploadedBy,
    DateTime UploadedAt
);
