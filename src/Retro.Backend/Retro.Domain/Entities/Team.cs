namespace Retro.Domain.Entities;

public sealed class Team : BaseEntity
{
    private Team()
    {
    }

    public Team(Guid workspaceId, string name)
    {
        WorkspaceId = workspaceId;
        Name = name.Trim();
    }

    public Guid WorkspaceId { get; private set; }

    public string Name { get; private set; } = null!;

    public Workspace Workspace { get; private set; } = null!;

    public ICollection<Retrospective> Retrospectives { get; private set; } = new List<Retrospective>();

    public void Rename(string name)
    {
        Name = name.Trim();
        Touch();
    }
}
