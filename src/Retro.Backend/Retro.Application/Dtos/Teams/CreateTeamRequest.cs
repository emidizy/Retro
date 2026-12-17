namespace Retro.Application.Dtos.Teams;

public sealed class CreateTeamRequest
{
    public Guid WorkspaceId { get; init; }

    public required string Name { get; init; }
}
