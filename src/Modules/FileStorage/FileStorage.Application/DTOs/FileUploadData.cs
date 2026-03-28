namespace FileStorage.Application.DTOs;

/// <summary>
/// Framework-agnostic file upload abstraction.
/// API layer maps IFormFile to this DTO before sending the command.
/// </summary>
public sealed record FileUploadData(
    Stream FileStream,
    string FileName,
    string ContentType,
    long Length);
