using Retro.Domain.Common;
using Retro.Domain.Identity.Entities;

namespace Retro.Domain.Teams.Entities;

public sealed class TeamMember : BaseEntity
{
    private TeamMember()
    {
    }

    public TeamMember(Guid teamId, Guid userId)
    {
        TeamId = teamId;
        UserId = userId;
        JoinedAt = DateTime.UtcNow;
    }

    public Guid TeamId { get; private set; }

    public Guid UserId { get; private set; }

    public DateTime JoinedAt { get; private set; }

    public Team Team { get; private set; } = null!;

    public User User { get; private set; } = null!;
}
