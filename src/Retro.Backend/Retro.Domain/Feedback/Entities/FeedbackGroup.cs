using Retro.Domain.Common;
using Retro.Domain.Retrospectives.Entities;

namespace Retro.Domain.Feedback.Entities;

public sealed class FeedbackGroup : BaseEntity
{
    private FeedbackGroup()
    {
    }

    public FeedbackGroup(Guid retrospectiveId, string title, Guid createdByParticipantId)
    {
        RetrospectiveId = retrospectiveId;
        Title = title.Trim();
        CreatedByParticipantId = createdByParticipantId;
    }

    public Guid RetrospectiveId { get; private set; }

    public string Title { get; private set; } = null!;

    public Guid CreatedByParticipantId { get; private set; }

    public Retrospective Retrospective { get; private set; } = null!;

    public RetrospectiveParticipant CreatedByParticipant { get; private set; } = null!;

    public ICollection<FeedbackItem> FeedbackItems { get; private set; } = new List<FeedbackItem>();

    public void Rename(string title)
    {
        Title = title.Trim();
        Touch();
    }
}
