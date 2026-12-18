using Retro.Domain.Common;
using Retro.Domain.Engagement.Entities;
using Retro.Domain.Retrospectives.Entities;

namespace Retro.Domain.Feedback.Entities;

public sealed class FeedbackItem : BaseEntity
{
    private FeedbackItem()
    {
    }

    public FeedbackItem(
        Guid retrospectiveId,
        Guid participantId,
        string content,
        Guid columnId,
        bool isAnonymous,
        bool isPrivate = false)
    {
        RetrospectiveId = retrospectiveId;
        ParticipantId = participantId;
        Content = content.Trim();
        ColumnId = columnId;
        IsAnonymous = isAnonymous;
        IsPrivate = isPrivate;
    }

    public Guid RetrospectiveId { get; private set; }

    public Guid ParticipantId { get; private set; }

    public string Content { get; private set; } = null!;

    public Guid ColumnId { get; private set; }

    public Guid? GroupId { get; private set; }

    public bool IsAnonymous { get; private set; }

    public bool IsPrivate { get; private set; }

    public Retrospective Retrospective { get; private set; } = null!;

    public RetrospectiveParticipant Participant { get; private set; } = null!;

    public RetrospectiveColumn Column { get; private set; } = null!;

    public FeedbackGroup? Group { get; private set; }

    public ICollection<Reaction> Reactions { get; private set; } = new List<Reaction>();

    public ICollection<Vote> Votes { get; private set; } = new List<Vote>();

    public void Edit(string content, bool isAnonymous)
    {
        Content = content.Trim();
        IsAnonymous = isAnonymous;
        Touch();
    }

    public void MoveToColumn(Guid columnId)
    {
        ColumnId = columnId;
        Touch();
    }

    public void AssignGroup(Guid? groupId)
    {
        GroupId = groupId;
        Touch();
    }

    public void SetPrivate(bool isPrivate)
    {
        IsPrivate = isPrivate;
        Touch();
    }
}
