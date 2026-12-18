using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Dtos;

public sealed class CreateWorkspaceInvitationRequest
{
    public required string Email { get; init; }

    public WorkspaceRole Role { get; init; } = WorkspaceRole.Member;

    public TeamAccessScope TeamAccessScope { get; init; } = TeamAccessScope.SelectedTeams;

    public List<Guid> TeamIds { get; init; } = [];
}
