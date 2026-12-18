using Retro.Domain.Common;

namespace Retro.Domain.Retrospectives.Entities;

public sealed class RetrospectiveParticipant : BaseEntity
{
    private RetrospectiveParticipant()
    {
    }

    public RetrospectiveParticipant(Guid retrospectiveId, Guid? userId, string displayName, bool isAnonymous)
    {
        RetrospectiveId = retrospectiveId;
        UserId = userId;
        DisplayName = displayName.Trim();
        IsAnonymous = isAnonymous;
        JoinedAt = DateTime.UtcNow;
        LastSeenAt = DateTime.UtcNow;
    }

    public Guid RetrospectiveId { get; private set; }

    public Guid? UserId { get; private set; }

    public string DisplayName { get; private set; } = null!;

    public bool IsAnonymous { get; private set; }

    public DateTime JoinedAt { get; private set; }

    public DateTime LastSeenAt { get; private set; }

    public Retrospective Retrospective { get; private set; } = null!;

    public void TouchPresence()
    {
        LastSeenAt = DateTime.UtcNow;
    }

    public void SetDisplayName(string displayName)
    {
        DisplayName = displayName.Trim();
        TouchPresence();
    }

    public void AnonymizeForClosedAccount()
    {
        UserId = null;
        DisplayName = "Anonymous";
        IsAnonymous = true;
        TouchPresence();
    }
}
