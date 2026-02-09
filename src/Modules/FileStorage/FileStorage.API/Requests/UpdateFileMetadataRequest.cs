using SharedKernel.Domain.Enums;

namespace FileStorage.API.Requests;

public sealed record UpdateFileMetadataRequest(
    string? NewFileName,
    FileAccessControl? AccessControl = null
);
