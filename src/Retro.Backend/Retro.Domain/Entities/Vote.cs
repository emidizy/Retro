namespace Retro.Domain.Entities;

public sealed class Vote : BaseEntity
{
    private Vote()
    {
    }

    public Vote(Guid feedbackItemId, Guid participantId)
    {
        FeedbackItemId = feedbackItemId;
        ParticipantId = participantId;
    }

    public Guid FeedbackItemId { get; private set; }

    public Guid ParticipantId { get; private set; }

    public FeedbackItem FeedbackItem { get; private set; } = null!;

    public RetrospectiveParticipant Participant { get; private set; } = null!;
}
