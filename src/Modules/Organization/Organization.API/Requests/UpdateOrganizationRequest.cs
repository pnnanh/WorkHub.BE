namespace Organization.API.Requests;

public sealed record UpdateOrganizationRequest(
    string Name,
    string? Description,
    string? Industry,
    string? LogoUrl);
