using Retro.Domain.Common;
using Retro.Domain.Retrospectives.Entities;

namespace Retro.Domain.Feedback.Entities;

public sealed class FeedbackGroup : BaseEntity
{
    private FeedbackGroup()
    {
    }

    public FeedbackGroup(Guid retrospectiveId, Guid columnId, string? title, Guid createdByParticipantId)
    {
        RetrospectiveId = retrospectiveId;
        ColumnId = columnId;
        Title = NormalizeTitle(title);
        CreatedByParticipantId = createdByParticipantId;
    }

    public Guid RetrospectiveId { get; private set; }

    public Guid ColumnId { get; private set; }

    public string? Title { get; private set; }

    public Guid CreatedByParticipantId { get; private set; }

    public Retrospective Retrospective { get; private set; } = null!;

    public RetrospectiveColumn Column { get; private set; } = null!;

    public RetrospectiveParticipant CreatedByParticipant { get; private set; } = null!;

    public ICollection<FeedbackItem> FeedbackItems { get; private set; } = new List<FeedbackItem>();

    public void Rename(string? title)
    {
        Title = NormalizeTitle(title);
        Touch();
    }

    private static string? NormalizeTitle(string? title)
        => string.IsNullOrWhiteSpace(title) ? null : title.Trim();
}
