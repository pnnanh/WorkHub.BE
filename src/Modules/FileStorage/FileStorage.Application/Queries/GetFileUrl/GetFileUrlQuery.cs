using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace FileStorage.Application.Queries.GetFileUrl;

public sealed record GetFileUrlQuery(Guid FileId, int ExpiryMinutes = 60) : IQuery<Result<FileUrlDto>>;

public sealed record FileUrlDto(
    Guid FileId,
    string Url,
    DateTime ExpiresAt
);
