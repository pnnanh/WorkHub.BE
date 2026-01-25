namespace FileStorage.API.Requests;

public sealed record ShareFileRequest(
    List<Guid>? UserIds,
    bool GeneratePublicLink,
    int? ExpiryMinutes);
