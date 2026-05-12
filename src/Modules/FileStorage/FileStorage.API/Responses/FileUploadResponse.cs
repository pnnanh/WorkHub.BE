namespace FileStorage.API.Responses;

public sealed record FileUploadResponse(Guid FileId, string FileName, long FileSize);
