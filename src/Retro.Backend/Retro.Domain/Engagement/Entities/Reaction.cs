using Retro.Domain.Common;
using Retro.Domain.Engagement.Enums;
using Retro.Domain.Feedback.Entities;
using Retro.Domain.Retrospectives.Entities;

namespace Retro.Domain.Engagement.Entities;

public sealed class Reaction : BaseEntity
{
    private Reaction()
    {
    }

    public Reaction(Guid feedbackItemId, Guid participantId, ReactionType reactionType)
    {
        FeedbackItemId = feedbackItemId;
        ParticipantId = participantId;
        ReactionType = reactionType;
    }

    public Guid FeedbackItemId { get; private set; }

    public Guid ParticipantId { get; private set; }

    public ReactionType ReactionType { get; private set; }

    public FeedbackItem FeedbackItem { get; private set; } = null!;

    public RetrospectiveParticipant Participant { get; private set; } = null!;
}
