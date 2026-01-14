using Microsoft.AspNetCore.Http;
using SharedKernel.Domain.Enums;

namespace FileStorage.API.Requests;

public class UploadFileRequest
{
    public IFormFile File { get; set; } = null!;
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public FileAccessControl AccessControl { get; set; } = FileAccessControl.Private;
}
