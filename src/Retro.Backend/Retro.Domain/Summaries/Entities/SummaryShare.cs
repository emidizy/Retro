using Retro.Domain.Common;
using Retro.Domain.Retrospectives.Entities;
using Retro.Domain.Teams.Entities;

namespace Retro.Domain.Summaries.Entities;

public sealed class SummaryShare : BaseEntity
{
    private SummaryShare()
    {
    }

    public SummaryShare(Guid retrospectiveId, Guid teamId, Guid sharedByUserId)
    {
        RetrospectiveId = retrospectiveId;
        TeamId = teamId;
        SharedByUserId = sharedByUserId;
        SharedAt = DateTime.UtcNow;
    }

    public Guid RetrospectiveId { get; private set; }

    public Guid TeamId { get; private set; }

    public Guid SharedByUserId { get; private set; }

    public DateTime SharedAt { get; private set; }

    public Retrospective Retrospective { get; private set; } = null!;

    public Team Team { get; private set; } = null!;

    public void ReassignSharer(Guid userId)
    {
        SharedByUserId = userId;
    }
}
