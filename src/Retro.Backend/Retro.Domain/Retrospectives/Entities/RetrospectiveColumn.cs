using Retro.Domain.Common;
using Retro.Domain.Feedback.Entities;

namespace Retro.Domain.Retrospectives.Entities;

public sealed class RetrospectiveColumn : BaseEntity
{
    private RetrospectiveColumn()
    {
    }

    public RetrospectiveColumn(Guid retrospectiveId, string title, int position)
    {
        RetrospectiveId = retrospectiveId;
        Title = title.Trim();
        Position = position;
    }

    public Guid RetrospectiveId { get; private set; }

    public string Title { get; private set; } = null!;

    public int Position { get; private set; }

    public Retrospective Retrospective { get; private set; } = null!;

    public ICollection<FeedbackItem> FeedbackItems { get; private set; } = new List<FeedbackItem>();

    public void Rename(string title)
    {
        Title = title.Trim();
        Touch();
    }

    public void SetPosition(int position)
    {
        Position = position;
        Touch();
    }
}
