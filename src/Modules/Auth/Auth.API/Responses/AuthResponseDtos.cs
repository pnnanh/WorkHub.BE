namespace Auth.API.Responses;

public sealed record AuthUserIdResponse(Guid UserId);

public sealed record AuthMessageResponse(string Message);
