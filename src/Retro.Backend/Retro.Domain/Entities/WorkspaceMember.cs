using Retro.Domain.Enums;

namespace Retro.Domain.Entities;

public sealed class WorkspaceMember : BaseEntity
{
    private WorkspaceMember()
    {
    }

    public WorkspaceMember(Guid workspaceId, Guid userId, WorkspaceRole role)
    {
        WorkspaceId = workspaceId;
        UserId = userId;
        Role = role;
        JoinedAt = DateTime.UtcNow;
    }

    public Guid WorkspaceId { get; private set; }

    public Guid UserId { get; private set; }

    public WorkspaceRole Role { get; private set; }

    public DateTime JoinedAt { get; private set; }

    public Workspace Workspace { get; private set; } = null!;

    public User User { get; private set; } = null!;

    public void ChangeRole(WorkspaceRole role)
    {
        Role = role;
        Touch();
    }
}
