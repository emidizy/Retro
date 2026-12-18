namespace Retro.Application.Workspaces.Dtos;

public sealed class AcceptWorkspaceInvitationResponse
{
    public Guid WorkspaceId { get; init; }

    public required string WorkspaceName { get; init; }
}
