using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace FileStorage.Application.Commands.ShareFile;

public sealed record ShareFileCommand(
    Guid FileId,
    List<Guid>? UserIds,
    bool GeneratePublicLink,
    int? ExpiryMinutes) : ICommand<Result<ShareFileResult>>;

public sealed record ShareFileResult(
    Guid FileId,
    string? PublicUrl,
    DateTime? ExpiresAt,
    List<Guid> SharedWithUsers
);
