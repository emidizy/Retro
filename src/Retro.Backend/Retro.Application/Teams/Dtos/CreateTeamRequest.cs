namespace Retro.Application.Teams.Dtos;

public sealed class CreateTeamRequest
{
    public Guid WorkspaceId { get; init; }

    public required string Name { get; init; }
}
