using Retro.Domain.Common;
using Retro.Domain.Retrospectives.Entities;

namespace Retro.Domain.Feedback.Entities;

public sealed class FeedbackDraft : BaseEntity
{
    private FeedbackDraft()
    {
    }

    public FeedbackDraft(
        Guid retrospectiveId,
        Guid participantId,
        Guid columnId,
        string content,
        bool isAnonymous,
        bool isPrivate = false)
    {
        RetrospectiveId = retrospectiveId;
        ParticipantId = participantId;
        ColumnId = columnId;
        Content = content.Trim();
        IsAnonymous = isAnonymous;
        IsPrivate = isPrivate;
    }

    public Guid RetrospectiveId { get; private set; }

    public Guid ParticipantId { get; private set; }

    public Guid ColumnId { get; private set; }

    public string Content { get; private set; } = null!;

    public bool IsAnonymous { get; private set; }

    public bool IsPrivate { get; private set; }

    public Retrospective Retrospective { get; private set; } = null!;

    public RetrospectiveParticipant Participant { get; private set; } = null!;

    public RetrospectiveColumn Column { get; private set; } = null!;

    public void Edit(string content, Guid columnId, bool isAnonymous, bool isPrivate)
    {
        Content = content.Trim();
        ColumnId = columnId;
        IsAnonymous = isAnonymous;
        IsPrivate = isPrivate;
        Touch();
    }

    public void MoveToColumn(Guid columnId)
    {
        ColumnId = columnId;
        Touch();
    }
}
