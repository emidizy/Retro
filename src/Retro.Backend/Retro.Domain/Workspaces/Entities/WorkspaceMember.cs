using Retro.Domain.Common;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Domain.Workspaces.Entities;

public sealed class WorkspaceMember : BaseEntity
{
    private WorkspaceMember()
    {
    }

    public WorkspaceMember(
        Guid workspaceId,
        Guid userId,
        WorkspaceRole role,
        TeamAccessScope teamAccessScope = TeamAccessScope.AllTeams)
    {
        WorkspaceId = workspaceId;
        UserId = userId;
        Role = role;
        TeamAccessScope = teamAccessScope;
        JoinedAt = DateTime.UtcNow;
    }

    public Guid WorkspaceId { get; private set; }

    public Guid UserId { get; private set; }

    public WorkspaceRole Role { get; private set; }

    public TeamAccessScope TeamAccessScope { get; private set; }

    public DateTime JoinedAt { get; private set; }

    public Workspace Workspace { get; private set; } = null!;

    public User User { get; private set; } = null!;

    public void ChangeRole(WorkspaceRole role)
    {
        Role = role;
        Touch();
    }

    public void SetTeamAccessScope(TeamAccessScope teamAccessScope)
    {
        TeamAccessScope = teamAccessScope;
        Touch();
    }
}
