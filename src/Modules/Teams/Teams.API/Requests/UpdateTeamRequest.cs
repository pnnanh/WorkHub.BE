namespace Teams.API.Requests;

public sealed record UpdateTeamRequest(
    string Name,
    string? Description);
