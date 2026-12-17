using Retro.Domain.ActionItems.Enums;
using Retro.Domain.Common;
using Retro.Domain.Feedback.Entities;
using Retro.Domain.Retrospectives.Entities;

namespace Retro.Domain.ActionItems.Entities;

public sealed class ActionItem : BaseEntity
{
    private ActionItem()
    {
    }

    public ActionItem(
        Guid retrospectiveId,
        string description,
        Guid? feedbackItemId,
        Guid? assignedToParticipantId,
        DateOnly? dueDate)
    {
        RetrospectiveId = retrospectiveId;
        Description = description.Trim();
        FeedbackItemId = feedbackItemId;
        AssignedToParticipantId = assignedToParticipantId;
        DueDate = dueDate;
        Status = ActionItemStatus.Open;
    }

    public Guid RetrospectiveId { get; private set; }

    public Guid? FeedbackItemId { get; private set; }

    public string Description { get; private set; } = null!;

    public Guid? AssignedToParticipantId { get; private set; }

    public DateOnly? DueDate { get; private set; }

    public ActionItemStatus Status { get; private set; }

    public Retrospective Retrospective { get; private set; } = null!;

    public FeedbackItem? FeedbackItem { get; private set; }

    public RetrospectiveParticipant? AssignedToParticipant { get; private set; }

    public void Update(string description, Guid? assignedToParticipantId, DateOnly? dueDate, ActionItemStatus status)
    {
        Description = description.Trim();
        AssignedToParticipantId = assignedToParticipantId;
        DueDate = dueDate;
        Status = status;
        Touch();
    }
}
