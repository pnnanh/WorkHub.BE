namespace FileStorage.Application.DTOs;

public sealed record FileDownloadDto(
    Stream FileStream,
    string ContentType,
    string OriginalFileName);
