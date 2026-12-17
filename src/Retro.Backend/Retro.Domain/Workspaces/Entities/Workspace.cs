using Retro.Domain.Common;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Domain.Workspaces.Entities;

public sealed class Workspace : BaseEntity
{
    private Workspace()
    {
    }

    public Workspace(string name, Guid ownerUserId)
    {
        Name = name.Trim();
        OwnerUserId = ownerUserId;
        Plan = WorkspacePlan.Free;
    }

    public string Name { get; private set; } = null!;

    public Guid OwnerUserId { get; private set; }

    public WorkspacePlan Plan { get; private set; }

    public User Owner { get; private set; } = null!;

    public ICollection<WorkspaceMember> Members { get; private set; } = new List<WorkspaceMember>();

    public ICollection<Team> Teams { get; private set; } = new List<Team>();

    public void Rename(string name)
    {
        Name = name.Trim();
        Touch();
    }

    public void ChangePlan(WorkspacePlan plan)
    {
        Plan = plan;
        Touch();
    }
}
